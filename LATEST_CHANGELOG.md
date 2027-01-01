## v4.2.0 (minor)

Changes since v4.1.0:

- Add allocation-free ScopedStyleVar.Push (#816) (matt-edmondson)
- Remove unnecessary null-forgiving operator in FilesystemBrowser (matt-edmondson)
- Bump the ktsu packages to their newest versions [patch] (Claude)
- Drop the workload restore that replaced the pinned iOS workload (Claude)
- Keep the pinned iOS workload when restoring packs (Claude)
- Hold the iOS simulator job on the iOS 26 SDK (Claude)
- Run the iOS simulator job on the Xcode 27 image (Claude)
- Let the iOS head build against the iOS 26.5 SDK (Claude)
- Build the iOS simulator apps for the framework they were restored for (Claude)
- Run the iOS build check on a macOS runner GitHub still offers (Claude)
- Replace the nested ternary in EvaluatePumpWarning with an if (Claude)
- Choose the pump warning in a pure helper and test it [patch] (Claude)
- Report where files were dropped, not where the pointer last moved [patch] (Claude)
- Warn once when a deferred-drawing pump skips frames with a dialog open [patch] (Claude)

