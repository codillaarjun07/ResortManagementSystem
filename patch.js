#!/usr/bin/env node
"use strict";

const fs = require("fs");
const path = require("path");

const PATCH_NAME = "guest-search-only-compact-header-v1";
const XAML_MARKER = "GUEST_COMPACT_SEARCH_HEADER_V1";
const VIEWMODEL_MARKER = "GUEST_DIRECTORY_SEARCH_ONLY_V1";

function fail(message) {
  console.error(`\n[${PATCH_NAME}] ERROR: ${message}`);
  process.exit(1);
}

function findProjectDirectory(startDirectory) {
  const directCandidates = [
    startDirectory,
    path.join(startDirectory, "ResortManagementSystem")
  ];

  for (const candidate of directCandidates) {
    if (fs.existsSync(path.join(candidate, "ResortManagementSystem.csproj"))) {
      return candidate;
    }
  }

  const queue = [{ directory: startDirectory, depth: 0 }];
  while (queue.length > 0) {
    const current = queue.shift();
    if (!current || current.depth > 4) continue;

    let entries;
    try {
      entries = fs.readdirSync(current.directory, { withFileTypes: true });
    } catch {
      continue;
    }

    for (const entry of entries) {
      if (!entry.isDirectory()) continue;
      if ([".git", ".vs", "bin", "obj", "node_modules"].includes(entry.name)) continue;

      const child = path.join(current.directory, entry.name);
      if (fs.existsSync(path.join(child, "ResortManagementSystem.csproj"))) {
        return child;
      }
      queue.push({ directory: child, depth: current.depth + 1 });
    }
  }

  return null;
}

function timestamp() {
  return new Date().toISOString().replace(/[:.]/g, "-");
}

function normalizeNewlines(value, newline) {
  return value.replace(/\r?\n/g, newline);
}

function findMatchingElementEnd(text, elementStart, tagName) {
  const tagPattern = new RegExp(`<\\/?${tagName}\\b[^>]*>`, "g");
  tagPattern.lastIndex = elementStart;

  let depth = 0;
  let match;
  while ((match = tagPattern.exec(text)) !== null) {
    const tag = match[0];
    const isClosing = tag.startsWith(`</${tagName}`);
    const isSelfClosing = /\/\s*>$/.test(tag);

    if (isClosing) {
      depth -= 1;
      if (depth === 0) return tagPattern.lastIndex;
    } else if (!isSelfClosing) {
      depth += 1;
    }
  }

  return -1;
}

function replaceHeader(xaml, newline) {
  const oldMarker = "GUEST_FILTERS_IN_HEADER_V1";
  const markerIndex = xaml.indexOf(oldMarker);
  if (markerIndex < 0) {
    fail(`Views/GuestsView.xaml is missing the expected ${oldMarker} marker. Apply the previous Guest Filters to Header patch first.`);
  }

  const commentStart = xaml.lastIndexOf("<!--", markerIndex);
  const lineStart = xaml.lastIndexOf("\n", commentStart) + 1;
  const borderStart = xaml.indexOf("<Border", markerIndex);
  if (commentStart < 0 || borderStart < 0) {
    fail("Could not locate the current Guest Management Center header block.");
  }

  const borderEnd = findMatchingElementEnd(xaml, borderStart, "Border");
  if (borderEnd < 0) {
    fail("Could not determine the end of the current Guest Management Center header block.");
  }

  const replacement = normalizeNewlines(`            <!-- ${XAML_MARKER} -->
            <Border Grid.Row="0"
                    Style="{StaticResource GuestGlassCardStyle}"
                    Margin="0,0,0,8"
                    Padding="14">
                <Grid>
                    <Grid.ColumnDefinitions>
                        <ColumnDefinition Width="*" />
                        <ColumnDefinition Width="Auto" />
                    </Grid.ColumnDefinitions>

                    <StackPanel VerticalAlignment="Center">
                        <TextBlock Text="GUEST MANAGEMENT CENTER"
                                   Foreground="{DynamicResource AccentBrush}"
                                   FontSize="11"
                                   FontWeight="Bold" />
                        <TextBlock Text="Profiles, stays, and guest activity in one place"
                                   Margin="0,3,0,0"
                                   Foreground="{DynamicResource TextPrimaryBrush}"
                                   FontSize="22"
                                   FontWeight="Bold" />
                        <TextBlock Text="Review contact details, room history, rental activity, payments, verification, and assistance requirements."
                                   Margin="0,4,0,0"
                                   Foreground="{DynamicResource TextSecondaryBrush}"
                                   FontSize="11" />
                    </StackPanel>

                    <StackPanel Grid.Column="1"
                                Orientation="Horizontal"
                                VerticalAlignment="Center"
                                Margin="18,0,0,0">
                        <Grid Width="330"
                              Height="40"
                              Margin="0,0,10,0">
                            <TextBox Text="{Binding SearchText, UpdateSourceTrigger=PropertyChanged}"
                                     Style="{StaticResource GuestTextBoxStyle}"
                                     Height="40"
                                     Padding="38,0,12,0"
                                     VerticalContentAlignment="Center"
                                     ToolTip="Search guest name, guest number, phone, email, or address" />
                            <TextBlock Text="&#xE721;"
                                       FontFamily="Segoe MDL2 Assets"
                                       Foreground="{DynamicResource MutedTextBrush}"
                                       FontSize="15"
                                       Margin="13,0,0,0"
                                       HorizontalAlignment="Left"
                                       VerticalAlignment="Center"
                                       IsHitTestVisible="False" />
                        </Grid>

                        <Button Content="Refresh"
                                Command="{Binding RefreshGuestsCommand}"
                                Style="{StaticResource GuestSecondaryButtonStyle}"
                                Height="40"
                                Margin="0,0,10,0" />
                        <Button Content="+ Add Guest"
                                Command="{Binding AddGuestCommand}"
                                Style="{StaticResource GuestPrimaryButtonStyle}"
                                Height="40" />
                    </StackPanel>
                </Grid>
            </Border>`, newline);

  let result = xaml.slice(0, lineStart) + replacement + xaml.slice(borderEnd);

  // Tighten the spacing below the summary cards and above the directory tabs.
  result = result.replace(
    /<Grid Grid\.Row="1" Margin="0,0,0,14">/,
    '<Grid Grid.Row="1" Margin="0,0,0,10">'
  );
  result = result.replace(
    /<Border Grid\.Row="2"\s+Style="\{StaticResource GuestGlassCardStyle\}"\s+Margin="0,0,0,10"/,
    '<Border Grid.Row="2"\n                    Style="{StaticResource GuestGlassCardStyle}"\n                    Margin="0,0,0,8"'
  );

  return result;
}

function disableRemovedFilters(viewModel) {
  const exactBlock = `        if (SelectedGuestTypeFilter != "All")\n            filtered = filtered.Where(item => item.PriorityLabel == SelectedGuestTypeFilter || item.GuestType == SelectedGuestTypeFilter);\n        if (SelectedVerificationFilter != "All")\n            filtered = filtered.Where(item => item.VerificationStatus == SelectedVerificationFilter);\n        if (SelectedCityFilter != "All")\n            filtered = filtered.Where(item => item.CityLabel == SelectedCityFilter);`;

  const normalized = viewModel.replace(/\r\n/g, "\n");
  if (!normalized.includes(exactBlock)) {
    fail("ViewModels/GuestsViewModel.cs does not contain the expected guest type, verification, and location filter block.");
  }

  const replacement = `        // ${VIEWMODEL_MARKER}\n        // The directory now uses only the search box and the selected activity tab.\n        // Hidden guest type, verification, and location values must not remove guest rows.`;

  return normalized.replace(exactBlock, replacement);
}

function basicXamlValidation(xaml) {
  const required = [
    XAML_MARKER,
    'Text="Profiles, stays, and guest activity in one place"',
    'Text="{Binding SearchText, UpdateSourceTrigger=PropertyChanged}"',
    'Command="{Binding RefreshGuestsCommand}"',
    'Command="{Binding AddGuestCommand}"',
    'Content="Guest Directory"'
  ];

  for (const token of required) {
    if (!xaml.includes(token)) fail(`Generated GuestsView.xaml is missing ${token}`);
  }

  const removed = [
    'ItemsSource="{Binding GuestTypeFilters}"',
    'ItemsSource="{Binding VerificationFilters}"',
    'ItemsSource="{Binding CityFilters}"',
    'Command="{Binding ClearFiltersCommand}"'
  ];

  for (const token of removed) {
    if (xaml.includes(token)) fail(`Generated GuestsView.xaml still contains removed filter control: ${token}`);
  }

  if (!xaml.trimStart().startsWith("<UserControl ") || !xaml.trimEnd().endsWith("</UserControl>")) {
    fail("Generated GuestsView.xaml does not have a complete UserControl root.");
  }
}

function main() {
  const projectDirectory = findProjectDirectory(process.cwd());
  if (!projectDirectory) {
    fail("Run this script from the repository root or a parent folder containing ResortManagementSystem.csproj.");
  }

  const xamlRelative = path.join("Views", "GuestsView.xaml");
  const viewModelRelative = path.join("ViewModels", "GuestsViewModel.cs");
  const xamlPath = path.join(projectDirectory, xamlRelative);
  const viewModelPath = path.join(projectDirectory, viewModelRelative);

  for (const filePath of [xamlPath, viewModelPath]) {
    if (!fs.existsSync(filePath)) fail(`Expected file not found: ${path.relative(projectDirectory, filePath)}`);
  }

  const originalXaml = fs.readFileSync(xamlPath, "utf8");
  const originalViewModel = fs.readFileSync(viewModelPath, "utf8");

  if (originalXaml.includes(XAML_MARKER) && originalViewModel.includes(VIEWMODEL_MARKER)) {
    console.log(`\n[${PATCH_NAME}] Already applied. No files were changed.`);
    console.log(`Project: ${projectDirectory}`);
    return;
  }

  if (originalXaml.includes(XAML_MARKER) !== originalViewModel.includes(VIEWMODEL_MARKER)) {
    fail("The patch appears partially applied. Restore the latest backup, then run this script again.");
  }

  const newline = originalXaml.includes("\r\n") ? "\r\n" : "\n";
  const updatedXaml = replaceHeader(originalXaml, newline);
  const updatedViewModelLf = disableRemovedFilters(originalViewModel);
  const updatedViewModel = normalizeNewlines(updatedViewModelLf, originalViewModel.includes("\r\n") ? "\r\n" : "\n");

  basicXamlValidation(updatedXaml);
  if (!updatedViewModel.includes(VIEWMODEL_MARKER)) fail("Generated GuestsViewModel.cs is missing the search-only marker.");

  const backupRoot = path.join(
    path.dirname(projectDirectory),
    ".guest-layout-patch-backup",
    `${PATCH_NAME}-${timestamp()}`
  );

  const staged = [
    { relative: xamlRelative, path: xamlPath, original: originalXaml, updated: updatedXaml },
    { relative: viewModelRelative, path: viewModelPath, original: originalViewModel, updated: updatedViewModel }
  ];

  // Back up every file before writing any change.
  for (const file of staged) {
    const backupPath = path.join(backupRoot, file.relative);
    fs.mkdirSync(path.dirname(backupPath), { recursive: true });
    fs.writeFileSync(backupPath, file.original, "utf8");
  }

  try {
    for (const file of staged) {
      fs.writeFileSync(file.path, file.updated, "utf8");
    }
  } catch (error) {
    for (const file of staged) {
      try { fs.writeFileSync(file.path, file.original, "utf8"); } catch { /* best effort rollback */ }
    }
    fail(`Writing failed and original files were restored: ${error.message}`);
  }

  console.log(`\n[${PATCH_NAME}] Patch applied successfully.`);
  console.log(`Project: ${projectDirectory}`);
  console.log(`Backup:  ${backupRoot}`);
  console.log("\nChanged files:");
  console.log(`  - ${xamlRelative}`);
  console.log(`  - ${viewModelRelative}`);
  console.log("\nLayout changes:");
  console.log("  - Removed Guest Type, Verification, Location, and Clear Filters controls");
  console.log("  - Moved the only remaining guest search box to the upper-right header");
  console.log("  - Kept Refresh and Add Guest next to search");
  console.log("  - Disabled the removed hidden filters so all matching guests are shown");
  console.log("  - Recovered vertical space for more guest information rows");
  console.log("\nNo Git commands, builds, commits, pushes, or database changes were run.");
}

main();
