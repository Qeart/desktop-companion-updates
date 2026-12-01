# Meter appearance and mouse input

Open Meter settings from the meter's three-dot menu, the Aurum hub or the tray.
Background transparency ranges from 0 to 90 percent. Only the frame background
alpha changes; window/content opacity remains 1 so names and metrics stay readable.
The saved setting is `MeterBackgroundOpacity` (default 0.88).

The bottom-left lock precedes the Odyle icon. `MeterClickThrough` is persisted.
Locking sets WS_EX_TRANSPARENT on the meter's layered HWND, closes its open
menus and disables moving/resizing. The small unlock icon has its own owned,
nonactivating HWND aligned to the footer in physical screen coordinates. It is
the only interactive part of the locked meter. Ctrl+Shift+L and the tray's lock
option provide additional ways to unlock. The settings dialog contains the
background slider, with no large lock button.

The input mechanism follows Microsoft's
[layered-window hit-testing documentation](https://learn.microsoft.com/en-us/windows/win32/winmsg/window-features#layered-windows).
It does not rely on HTTRANSPARENT, whose documented forwarding applies to windows
[in the same thread](https://learn.microsoft.com/en-us/windows/win32/inputdev/wm-nchittest).

The unlock surface follows movement/layout/DPI changes and hides with the meter.
Changing ResizeMode can temporarily detach WPF content, so positioning waits
until the footer has a PresentationSource. Only changed bounds update the HWND.
No mouse hook, input injection, game modification or capture-path change is used.

Verification uses a separate test process behind a preview meter. Native
WindowFromPoint resolves to that other process through the locked body, resolves
to the independent unlock surface over the lock, and returns to the meter after
unlocking. Move, hide/show, initial locked state and background-only alpha are
also checked. No synthetic mouse clicks are sent to the game or desktop.

Menu controls use Aurum templates for context menus, menu items, separators and
the settings slider. Existing actions remain in their original handlers.
