#!/usr/bin/env node
'use strict';

/**
 * ResortManagementSystem login field alignment hotfix
 *
 * Fixes:
 *  - Username and password fields use the same width and height.
 *  - Show/Hide stays inside the password field.
 *  - Adds a small, consistent gap before the SIGN IN button.
 *
 * Run from the repository root:
 *   node apply-login-field-spacing-hotfix.js
 *
 * This script creates a backup and does not build, run git, commit, or push.
 */

const fs = require('fs');
const path = require('path');

const root = process.cwd();
const projectDir = path.join(root, 'ResortManagementSystem');
const projectFile = path.join(projectDir, 'ResortManagementSystem.csproj');
const loginFile = path.join(projectDir, 'Views', 'LoginWindow.xaml');

if (!fs.existsSync(projectFile)) {
  console.error('Could not find ResortManagementSystem/ResortManagementSystem.csproj.');
  console.error('Run this script from the ResortManagementSystem repository root.');
  process.exit(1);
}

if (!fs.existsSync(loginFile)) {
  console.error(`Missing required file: ${path.relative(root, loginFile)}`);
  process.exit(1);
}

const stamp = new Date().toISOString().replace(/[:.]/g, '-');
const backupRoot = path.join(root, '.design-patch-backup', `login-field-spacing-${stamp}`);
let changed = false;

function normalize(text) {
  return text.replace(/\r\n/g, '\n');
}

function findContainingElement(text, marker, tagName) {
  const markerIndex = text.indexOf(marker);
  if (markerIndex < 0) return null;

  const openPattern = new RegExp(`<${tagName}(?=[\\s>])`, 'g');
  let openIndex = -1;
  let match;
  while ((match = openPattern.exec(text)) !== null) {
    if (match.index > markerIndex) break;
    openIndex = match.index;
  }
  if (openIndex < 0) return null;

  const tokenPattern = new RegExp(`<\\/?${tagName}(?=[\\s>])[^>]*>`, 'g');
  tokenPattern.lastIndex = openIndex;
  let depth = 0;
  let token;

  while ((token = tokenPattern.exec(text)) !== null) {
    const value = token[0];
    const closing = value.startsWith(`</${tagName}`);
    const selfClosing = /\/\s*>$/.test(value);

    if (closing) {
      depth -= 1;
      if (depth === 0) {
        return { start: openIndex, end: tokenPattern.lastIndex };
      }
      continue;
    }

    if (selfClosing) {
      if (depth === 0 && token.index === openIndex) {
        return { start: openIndex, end: tokenPattern.lastIndex };
      }
      continue;
    }

    depth += 1;
  }

  return null;
}

function replaceContainingElement(text, marker, tagName, replacement) {
  const range = findContainingElement(text, marker, tagName);
  if (!range) return null;
  const stableReplacement = replacement.replace(/^\s+/, '');
  return text.slice(0, range.start) + stableReplacement + text.slice(range.end);
}

function upsertAttributeInStartTag(text, marker, attribute, value) {
  const markerIndex = text.indexOf(marker);
  if (markerIndex < 0) return null;

  const tagStart = text.lastIndexOf('<', markerIndex);
  const tagEnd = text.indexOf('>', markerIndex);
  if (tagStart < 0 || tagEnd < 0) return null;

  let tag = text.slice(tagStart, tagEnd + 1);
  const attributePattern = new RegExp(`\\s${attribute}="[^"]*"`);
  if (attributePattern.test(tag)) {
    tag = tag.replace(attributePattern, ` ${attribute}="${value}"`);
  } else {
    const closeToken = /\/\s*>$/.test(tag) ? '/>' : '>';
    tag = tag.slice(0, -closeToken.length) + `\n                                ${attribute}="${value}"` + closeToken;
  }

  return text.slice(0, tagStart) + tag + text.slice(tagEnd + 1);
}

function patchLogin(xaml) {
  let next = normalize(xaml);

  next = next.replace(/^[ \t]*<!-- Password field with an integrated Show\/Hide control -->\n/gm, '');
  next = next.replace(/^[ \t]*<!-- Aligned login fields -->\n/gm, '');

  const usernameField = `                        <!-- Aligned login fields -->
                        <TextBox Height="48"
                                 Margin="0,7,0,16"
                                 Padding="14,0"
                                 HorizontalAlignment="Stretch"
                                 VerticalContentAlignment="Center"
                                 Style="{StaticResource LoginInputStyle}"
                                 Text="{Binding Username, UpdateSourceTrigger=PropertyChanged}" />`;

  const usernameResult = replaceContainingElement(
    next,
    'Text="{Binding Username, UpdateSourceTrigger=PropertyChanged}"',
    'TextBox',
    usernameField
  );

  if (usernameResult === null) {
    throw new Error('Could not locate the Username TextBox in LoginWindow.xaml.');
  }
  next = usernameResult;

  const passwordField = `                        <Grid Height="48"
                              Margin="0,7,0,0"
                              HorizontalAlignment="Stretch">
                            <Border Background="{DynamicResource InputBackgroundBrush}"
                                    BorderBrush="{DynamicResource InputBorderBrush}"
                                    BorderThickness="1"
                                    CornerRadius="10" />

                            <PasswordBox x:Name="PasswordInput"
                                         Height="48"
                                         Padding="14,0,88,0"
                                         HorizontalAlignment="Stretch"
                                         VerticalContentAlignment="Center"
                                         Background="Transparent"
                                         BorderThickness="0"
                                         Foreground="{DynamicResource InputForegroundBrush}"
                                         Style="{StaticResource LoginPasswordStyle}"
                                         PasswordChanged="PasswordInput_PasswordChanged" />

                            <TextBox x:Name="VisiblePasswordInput"
                                     Height="48"
                                     Padding="14,0,88,0"
                                     HorizontalAlignment="Stretch"
                                     VerticalContentAlignment="Center"
                                     Background="Transparent"
                                     BorderThickness="0"
                                     Foreground="{DynamicResource InputForegroundBrush}"
                                     Style="{StaticResource LoginInputStyle}"
                                     Text="{Binding Password, UpdateSourceTrigger=PropertyChanged}"
                                     Visibility="Collapsed" />

                            <CheckBox x:Name="ShowPasswordCheckBox"
                                      Width="70"
                                      Height="32"
                                      Margin="0,0,7,0"
                                      HorizontalAlignment="Right"
                                      VerticalAlignment="Center"
                                      Cursor="Hand"
                                      Focusable="False"
                                      Checked="ShowPasswordCheckBox_Checked"
                                      Unchecked="ShowPasswordCheckBox_Unchecked">
                                <CheckBox.Template>
                                    <ControlTemplate TargetType="CheckBox">
                                        <Border x:Name="RevealBorder"
                                                Background="{DynamicResource SurfaceMutedBrush}"
                                                BorderBrush="{DynamicResource InputBorderBrush}"
                                                BorderThickness="1"
                                                CornerRadius="8">
                                            <TextBlock x:Name="RevealText"
                                                       Text="Show"
                                                       Foreground="{DynamicResource TextSecondaryBrush}"
                                                       FontSize="12"
                                                       FontWeight="SemiBold"
                                                       HorizontalAlignment="Center"
                                                       VerticalAlignment="Center" />
                                        </Border>
                                        <ControlTemplate.Triggers>
                                            <Trigger Property="IsMouseOver" Value="True">
                                                <Setter TargetName="RevealBorder" Property="BorderBrush" Value="{DynamicResource AccentBrush}" />
                                                <Setter TargetName="RevealText" Property="Foreground" Value="{DynamicResource AccentBrush}" />
                                            </Trigger>
                                            <Trigger Property="IsChecked" Value="True">
                                                <Setter TargetName="RevealBorder" Property="Background" Value="{DynamicResource AccentSoftBrush}" />
                                                <Setter TargetName="RevealBorder" Property="BorderBrush" Value="{DynamicResource AccentBrush}" />
                                                <Setter TargetName="RevealText" Property="Text" Value="Hide" />
                                                <Setter TargetName="RevealText" Property="Foreground" Value="{DynamicResource AccentBrush}" />
                                            </Trigger>
                                            <Trigger Property="IsEnabled" Value="False">
                                                <Setter TargetName="RevealBorder" Property="Opacity" Value="0.45" />
                                            </Trigger>
                                        </ControlTemplate.Triggers>
                                    </ControlTemplate>
                                </CheckBox.Template>
                            </CheckBox>
                        </Grid>`;

  const passwordResult = replaceContainingElement(next, 'x:Name="PasswordInput"', 'Grid', passwordField);
  if (passwordResult === null) {
    throw new Error('Could not locate the Password field Grid in LoginWindow.xaml.');
  }
  next = passwordResult;

  let signInResult = upsertAttributeInStartTag(next, 'Command="{Binding LoginCommand}"', 'Height', '48');
  if (signInResult === null) {
    throw new Error('Could not locate the SIGN IN button in LoginWindow.xaml.');
  }
  next = signInResult;

  signInResult = upsertAttributeInStartTag(next, 'Command="{Binding LoginCommand}"', 'Margin', '0,12,0,0');
  if (signInResult === null) {
    throw new Error('Could not update the SIGN IN button spacing.');
  }
  next = signInResult;

  signInResult = upsertAttributeInStartTag(next, 'Command="{Binding LoginCommand}"', 'HorizontalAlignment', 'Stretch');
  if (signInResult === null) {
    throw new Error('Could not update the SIGN IN button alignment.');
  }
  next = signInResult;

  return next;
}

try {
  const original = fs.readFileSync(loginFile, 'utf8');
  const updated = patchLogin(original);

  if (normalize(original) === normalize(updated)) {
    console.log('[hotfix] login field spacing is already applied');
    console.log('[hotfix] no build, git, commit, or push commands were run');
    process.exit(0);
  }

  const relative = path.relative(root, loginFile);
  const backupFile = path.join(backupRoot, relative);
  fs.mkdirSync(path.dirname(backupFile), { recursive: true });
  fs.writeFileSync(backupFile, original, 'utf8');
  fs.writeFileSync(loginFile, updated, 'utf8');

  changed = true;
  console.log(`[hotfix] updated ${relative}`);
  console.log(`[hotfix] backup saved to ${path.relative(root, backupRoot)}`);
  console.log('[hotfix] username and password fields now match');
  console.log('[hotfix] added a small gap before SIGN IN');
  console.log('[hotfix] no build, git, commit, or push commands were run');
} catch (error) {
  console.error(`[hotfix] ${error.message}`);
  process.exit(1);
}
