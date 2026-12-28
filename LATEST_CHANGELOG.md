## v4.0.1 (patch)

Changes since v4.0.0:

- Close the window after the frame that calls Stop [patch] (Claude)
- Read NUMPAD key names, and keep the save dialog's tests inside the file name limit [patch] (Claude)
- Step through typed text with a while loop instead of moving the for counter (Claude)
- Test the desktop controller's typed-character queue with an emoji (Claude)
- Queue a typed emoji as one codepoint, so text fields store valid UTF-8 [patch] (Claude)
- Consult OnClosing once when the close button is clicked [patch] (Claude)
- Show the Bulkhead, Sortie, Phosphor and Monsoon looks in the README (Claude)
- Combine the theme preview's window and tab bar checks (Claude)
- Render a preview of every built-in theme for the README (Claude)
- Bind the resolved image with a pattern instead of dereferencing a nullable (Claude)
- Send only local image sources to ImageResolver [patch] (Claude)
- Test that the controller wires and unwires the leave and focus handlers (Claude)
- Tell ImGui when the pointer leaves the window and when focus changes (Claude)
- Scroll in ImGui's horizontal sign and keep natural scrolling under SDL3 (Claude)
- Test the sequencer adapter's null-guarded Get and UTF-8 label encoding (Claude)
- Test that disposing ImGuiAppHarness destroys its context and allows a new Start (Claude)
- [patch] Refuse a root or a trailing-separator path as a file dialog's file (Claude)
- Test the markdown parse cache's 32-entry bound and oldest-first eviction (Claude)
- Merge main into dependabot/nuget/Polyfill-12.0.0 (Claude)

