**[简体中文](README.md)** | **English**

# Windows Context Menu Manager — Local Improvements

This repository contains a Windows context-menu management tool for viewing, enabling, disabling, and locating context-menu entries for files, folders, desktop backgrounds, New, Send To, Open With, Shell, and ShellEx items.

## Attribution and upstream project

This project is based on the open-source project [BluePointLilac/ContextMenuManager](https://github.com/BluePointLilac/ContextMenuManager).

The original author, original copyright, and MIT License remain credited to the upstream project. This repository keeps the original project as its functional and structural foundation and adds local improvements to the interface, stability, testing, and menu-origin detection.

Upstream links:

- [GitHub](https://github.com/BluePointLilac/ContextMenuManager)
- [Gitee](https://gitee.com/BluePointLilac/ContextMenuManager)

## Local improvements

### Interface and interaction

- Refined the main window with a dark toolbar, light sidebar, white list area, and restrained blue selection state.
- Reworked sidebar selection rendering into a single drawing surface and fixed stale labels and blue selection blocks during rapid navigation.
- Fixed the first-launch state where the menu list was loaded but the content area remained hidden.
- Added System, Software, and Unknown origin badges for Shell and ShellEx entries.
- Sorts software entries first and keeps Windows system entries at the bottom to reduce accidental system-menu changes.

### Menu-origin detection

- Checks command, icon, and associated-file paths before relying on registry key names.
- Recognizes Windows, System32, Explorer, and CommandStore sources.
- Recognizes Program Files, AppData, and common third-party software identifiers.
- Added name detection for WPS, Kingsoft, WinRAR, 7-Zip, OneDrive, Notepad++, Adobe, Foxit, and other common applications.
- Keeps entries as Unknown when the available evidence is insufficient.

### Stability and security

- Restricts network requests to HTTPS and adds timeouts, cleanup, and atomic replacement of temporary files.
- Disables DTD and external entities when parsing XML dictionaries to reduce XXE risk.
- Added registry-path validation, privilege-handle cleanup, Shell/PIDL cleanup, and temporary-file cleanup.
- Improved async window-disposal handling, duplicate-click protection, configuration synchronization, and shutdown error handling.
- Added event unsubscription, icon-resource cleanup, and empty-collection/index guards.

### Tests

- `tools/smoke-test.ps1` checks build, startup, single-instance behavior, and resource loading.
- `tools/layout-test.ps1` checks window geometry, layout relationships, and sidebar-switch rendering.
- `tools/regression-test.ps1` runs startup, layout, isolated registry, network-input, and configuration-write checks.

## Main features

- Enable or disable context-menu entries for files, folders, New, Send To, Open With, file types, ShellEx, Internet Explorer, and Win+X.
- Change menu text, icons, positions, and selected display conditions.
- Locate registry entries, source files, and commands.
- Export or delete registry entries.
- Add custom menu items and commands.
- Distinguish Windows system entries, third-party software entries, and entries whose origin cannot yet be confirmed.

## Build and run

Open `ContextMenuManager.sln` with Visual Studio 2015+ or a compatible Build Tools installation, then build the Debug or Release configuration.

The Release output is located at:

`ContextMenuManager/bin/Release/ContextMenuManager.exe`

The project targets .NET Framework. The required runtime depends on the project configuration and the target Windows environment.

## Notes

- This application reads and writes registry and context-menu configuration. Create a restore point or export relevant registry entries before making changes.
- Avoid running multiple context-menu management tools at the same time.
- If you are unfamiliar with the registry, use the enable/disable switches and be cautious with permanent deletion and detailed editing.
- System, Software, and Unknown labels are evidence-based classifications using registry data, commands, paths, and names. Special entries may still require manual review.
- Some changes require refreshing or restarting Windows Explorer before they take effect.

## License and resources

The upstream project uses the MIT License; see [LICENSE](LICENSE). Icons, language files, and other third-party resources from the upstream project remain subject to their original licenses and attribution requirements.

See [OPTIMIZATION-AUDIT.md](OPTIMIZATION-AUDIT.md) for the local improvement record.
