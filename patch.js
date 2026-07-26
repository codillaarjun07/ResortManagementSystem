#!/usr/bin/env node
'use strict';

/**
 * ResortManagementSystem ActiveConnectionText binding hotfix
 *
 * Fixes:
 *   System.InvalidOperationException:
 *   A TwoWay or OneWayToSource binding cannot work on the read-only
 *   property 'ActiveConnectionText'.
 *
 * Run from the repository root:
 *   node apply-resort-active-connection-binding-hotfix.js
 *
 * Behavior:
 *   - Allows dirty working trees
 *   - Creates timestamped backups
 *   - Does not build
 *   - Does not run Git
 *   - Does not commit or push
 *   - Safe to run more than once
 */

const fs = require('fs');
const path = require('path');

const root = process.cwd();
const projectDir = path.join(root, 'ResortManagementSystem');
const projectFile = path.join(projectDir, 'ResortManagementSystem.csproj');

if (!fs.existsSync(projectFile)) {
  console.error('Could not find ResortManagementSystem/ResortManagementSystem.csproj.');
  console.error('Run this script from the repository root.');
  process.exit(1);
}

const candidateFiles = [
  path.join(projectDir, 'Views', 'SettingsView.xaml'),
  path.join(projectDir, 'Views', 'ConnectionSettingsWindow.xaml')
].filter(fs.existsSync);

if (candidateFiles.length === 0) {
  console.error('Could not find SettingsView.xaml or ConnectionSettingsWindow.xaml.');
  process.exit(1);
}

const stamp = new Date().toISOString().replace(/[:.]/g, '-');
const backupRoot = path.join(
  root,
  '.database-patch-backup',
  `active-connection-binding-hotfix-${stamp}`
);

function patchBinding(content) {
  let updated = content;

  // Normal binding form:
  // Text="{Binding ActiveConnectionText}"
  updated = updated.replace(
    /\{Binding\s+ActiveConnectionText\s*\}/g,
    '{Binding ActiveConnectionText, Mode=OneWay}'
  );

  // Binding form with existing options but no Mode.
  updated = updated.replace(
    /\{Binding\s+ActiveConnectionText\s*,\s*(?![^}]*\bMode\s*=)([^}]*)\}/g,
    (_match, options) =>
      `{Binding ActiveConnectionText, Mode=OneWay, ${options.trim()}}`
  );

  // Incorrect explicit TwoWay / OneWayToSource modes.
  updated = updated.replace(
    /\{Binding\s+ActiveConnectionText([^}]*)\bMode\s*=\s*(?:TwoWay|OneWayToSource)([^}]*)\}/g,
    (_match, before, after) =>
      `{Binding ActiveConnectionText${before}Mode=OneWay${after}}`
  );

  return updated;
}

let changed = 0;
let found = false;

for (const file of candidateFiles) {
  const original = fs.readFileSync(file, 'utf8');

  if (!original.includes('ActiveConnectionText')) {
    console.log(`[skip] ${path.relative(root, file)} does not contain ActiveConnectionText`);
    continue;
  }

  found = true;
  const updated = patchBinding(original);
  const relative = path.relative(root, file);

  if (updated === original) {
    console.log(`[skip] ${relative} already uses a OneWay binding`);
    continue;
  }

  const backupFile = path.join(backupRoot, relative);
  fs.mkdirSync(path.dirname(backupFile), { recursive: true });
  fs.writeFileSync(backupFile, original, 'utf8');
  fs.writeFileSync(file, updated, 'utf8');

  changed += 1;
  console.log(`[fixed] ${relative}`);
}

if (!found) {
  console.error('ActiveConnectionText was not found in the expected XAML files.');
  console.error('Search the project for "ActiveConnectionText" and set its binding to Mode=OneWay.');
  process.exit(1);
}

console.log('');

if (changed > 0) {
  console.log(`[done] Updated ${changed} file(s).`);
  console.log(`[backup] ${path.relative(root, backupRoot)}`);
} else {
  console.log('[done] No changes were needed.');
}

console.log('[note] No build, Git, commit, or push commands were run.');
