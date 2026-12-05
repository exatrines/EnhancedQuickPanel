# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [1.5.0.0] - 2026-12-05

### Added

- Added page shortcuts. A slot opens a panel page by number, drawn at its display size. Style settings set the background and text colors, and a slot can override either color

### Changed

- Corner icon, slot outline, and page shortcut settings use the same group headings as cooldown and stack count

## [1.4.1.0] - 2026-10-30

### Changed

- The settings window title bar shows the plugin version
- Builtin MirageUI themes always use the current White and Black presets. A saved copy does not replace them

## [1.4.0.0] - 2026-10-30

### Added

- Style settings can change slot tooltip text size. The default scale is 1, which matches the previous size. Other sizes use a font built at that size, so the text stays sharp
- Style settings can blur the panel window. Strength is 0–8 and starts at 0. The blur has no tint or grain, and Dalamud's style background blur is not applied to this plugin's windows. The slider's info icon notes the per-frame cost and that an opaque window background covers the blur

### Changed

- Updated the settings window to the latest MirageUI. The panel overlay still takes its colors, blur, and text from Style settings
- Cooldown, stack count, quantity, and macro gear labels stay sharp when their text size changes

## [1.3.0.0] - 2026-10-12

### Added

- Edit mode can assign actions, items, gear sets, field markers, target markers, macros, and Dalamud shortcuts from the slot kind list
- Items that can be HQ appear as both NQ and HQ in the item list

### Changed

- Delete in the slot editor, page list, and context menu stays grayed out until Shift is held
- Overlay icon buttons have no idle frame or background; hover uses the panel button hover color
- Slot-editor and context-menu tooltips use the same colors as panel dropdowns
- Choosing a slot kind other than Text Command no longer writes the slot until an item is chosen from the list

## [1.2.0.0] - 2026-10-07

### Added

- Inventory and Collection Key Items can be dropped onto slots

## [1.1.1.0] - 2026-10-05

### Changed

- Corner-icon editing uses the header slot icon for preview and corner selection. Color and size can be set per corner, including locked Dalamud type marks and the Dev wrench. Those marks cannot be replaced, and the icon list is hidden while they are selected

## [1.1.0.0] - 2026-10-05

### Added

- Plugin and macro slots can refresh their icon from the slot context menu
- Dev plugin icons use the manifest IconUrl, same as third-party plugins
- Slot icons can show Font Awesome marks in each corner, with a style default color and size, and an optional per-slot color. Dalamud shortcuts keep their type icon in the bottom-right corner. Dev plugins can lock that corner to a wrench with its own color
- Slots can show a colored outline. Off by default; any slot can set color and thickness, or use the style defaults
- Overlay position can be locked from the panel context menu, or from an optional header button (off by default, hidden while collapsed). Dragging slots, header buttons, or empty padding still moves the window unless that is turned off in Other settings
- Edit mode can place the page list and slot editor on either side of the panel

### Changed

- Corner-icon and outline editors replace the slot editor body instead of opening a separate window

### Fixed

- Refreshing a plugin icon now reloads the new image instead of keeping the previous texture
- Configuration load ignores nested JSON nulls, and save no longer writes null properties
- Hiding the page name still lets that header strip move the overlay

## [1.0.14.0] - 2026-09-30

### Fixed

- Reinstalling a plugin no longer breaks its shortcut when only one copy of that plugin is installed
- Uninstalled plugin slots show a red X on the icon

## [1.0.13.0] - 2026-09-29

### Fixed

- Dropping the first gear set onto a slot now works. Index 0 is valid for gear sets, markers, and field markers

## [1.0.12.0] - 2026-09-27

### Fixed

- Loading a saved config no longer fails when a setting is JSON null. Those keys are dropped and the current defaults are used

## [1.0.11.0] - 2026-09-26

### Added

- Left and right placement for the edit and collapse buttons. Putting collapse on the right expands the panel to the left

### Changed

- Header settings show the page name button, with click-to-select and scroll-to-switch nested under it
- Empty slot frames and switching pages by scrolling the panel are under Other

## [1.0.10.0] - 2026-09-25

### Changed

- The plugin icon is served from this repository (`Data/plugin-icon.png`) instead of DalamudPlugins

## [1.0.9.0] - 2026-09-25

### Changed

- Delete on the page list and in the slot editor now requires Shift, matching the overlay context menu

## [1.0.8.0] - 2026-09-25

### Added

- Hide the page name on the overlay header. The edit button stays on the right
- Switch pages with the mouse wheel on the page name button (on by default) or anywhere on the panel, including slots (off by default)
- Switch page on the overlay context menu, with a scrollable submenu of page names

## [1.0.7.0] - 2026-09-17

### Changed

- The settings window uses the latest MirageUI. Open the plugin page from the title bar or the sidebar icon (Discord and Support). The left-column footer links are gone
- Settings opens on the Settings tab when nothing is selected

## [1.0.6.0] - 2026-09-16

### Fixed

- Macro slot icons are resolved once and reused, so an overlay full of macros is cheaper to draw. Editing the slot or changing zones refreshes them

## [1.0.5.0] - 2026-09-16

### Changed

- Plugin shortcut icons now follow the Dalamud installer: official plugins from Dip17, third-party plugins from IconUrl, and only development installs from the plugin folder. Each icon is downloaded once and kept locally

### Added

- A notification and a short overlay/picker hint while plugin icons are downloading

## [1.0.4.0] - 2026-09-15

### Fixed

- Plugin shortcut slots reuse the installed plugin's icon file instead of asking Dalamud for it every frame

## [1.0.3.0] - 2026-09-15

### Fixed

- The plugin picker only draws visible rows, so choosing a plugin is cheaper with many installs
- An expanded overlay refreshes action usability less often and reuses game icon lookups
- Slot icons no longer throw when Dalamud disposes a texture wrap

## [1.0.2.0] - 2026-09-15

### Changed

- Plugin repository install and update links now point at this release's zip instead of `latest`

### Fixed

- Drawing an expanded overlay no longer rebuilds the installed-plugin list for every plugin slot each frame

## [1.0.1.0] - 2026-09-14

### Added

- Plugin slot editor lists installed plugins with icons and search (name, author, or internal name). Same-named installs are separate rows
- Plugin slots remember the chosen install, so left / right / middle-click stay on that copy when another plugin shares the same internal name

### Changed

- Plugin listing in the slot editor is always the search list (the combo picker is gone)
- Plugin icon on the pink frame used for DalamudPlugins

### Fixed

- Enabling a plugin is refused when another copy of the same internal name is already loaded
- A slot no longer silently switches to a different copy if the chosen install is missing

## [1.0.0.0] - 2026-09-11

### Added

- Plugin shortcut slots. Left-click opens Main UI (or Config if there is no Main UI); right-click opens Config (or Main). Middle-click can enable or disable the plugin (not this plugin itself). Loaded plugins with neither Main nor Config UI are omitted from the picker. Settings control the middle-click toggle and whether right-click opens plugin settings instead of the slot menu
- Dalamud shortcut slots for the plugin installer, Dalamud settings, Data, and Log
- Overlay collapse from the header button and the context menu. The collapsed state is saved; only the expand control remains while collapsed
- Slot actions on the overlay context menu: execute, edit, delete (hold Shift), type-specific lists (`/macro`, `/action`, `/inventory`), and plugin window / settings / enable-disable
- Extra layouts besides native `5×5`: `5×10`, `10×5`, and `10×10`. The size is shared by every page
- Settings format `v1` (`ConfigVersion`). Existing `0.1.3.0` settings are migrated on load; a backup is written first. Unreadable or newer files abort plugin load instead of replacing them with defaults

### Changed

- Right-click a slot to show panel items under **Enhanced Quick Panel** and that slot’s actions under the slot name. Shift+right-click (or chrome) still opens the panel menu only
- Hold-and-move on chrome or a slot drags the overlay; a click without moving still clicks
- License is now AGPL-3.0-or-later

### Fixed

- Releasing the mouse over a different slot no longer runs that slot

## [0.1.3.0] - 2026-07-28

Customizable quick panel overlay with pages, native import, and style presets.

[Unreleased]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.2.0.0...HEAD
[1.2.0.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.1.1.0...v1.2.0.0
[1.1.1.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.1.0.0...v1.1.1.0
[1.1.0.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.14.0...v1.1.0.0
[1.0.14.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.13.0...v1.0.14.0
[1.0.13.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.12.0...v1.0.13.0
[1.0.12.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.11.0...v1.0.12.0
[1.0.11.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.10.0...v1.0.11.0
[1.0.10.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.9.0...v1.0.10.0
[1.0.9.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.8.0...v1.0.9.0
[1.0.8.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.7.0...v1.0.8.0
[1.0.7.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.6.0...v1.0.7.0
[1.0.6.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.5.0...v1.0.6.0
[1.0.5.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.4.0...v1.0.5.0
[1.0.4.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.3.0...v1.0.4.0
[1.0.3.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.2.0...v1.0.3.0
[1.0.2.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.1.0...v1.0.2.0
[1.0.1.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v1.0.0.0...v1.0.1.0
[1.0.0.0]: https://github.com/exatrines/EnhancedQuickPanel/compare/v0.1.3.0...v1.0.0.0
[0.1.3.0]: https://github.com/exatrines/EnhancedQuickPanel/releases/tag/v0.1.3.0
