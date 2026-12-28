# FarinaBook 0.8.1 beta verification

## Regressions covered

| Area | Observed in 0.8.0 or found in review | Change |
| --- | --- | --- |
| Win+A controls | A mouse release raised a click without a press | Require a captured press and release inside the same control |
| Touch Bar | A recent log from an earlier process could appear live | Only submitted frames in the running process update the panel status |
| USB retry | A retry command could wait on the automatic retry timer | A process-local signal wakes the retry loop and expires after use |
| Favorites | Broken JSON or a null entry could prevent the list loading | Validate the list, recover the previous save when available and keep damaged contents on replacement |
| App shortcuts | An existing Fortnite shortcut could appear missing | Recognize the designated Epic launch target alongside Windows apps |
| Display and keyboard | Concurrent slider changes could drop one target | Keep the latest value separately for each control |
| Trackpad and video | Changing windows or tracks could leave a gesture pending | Cancel interrupted gestures and stale timeline drags |
| Setup | An old or incomplete hardware build could be selected | Check the version marker and expected components before launch |
| Desktop smoke test | The test failed when another renderer owned the physical device | Use simulated data and a separate test lock |

## Checks run

- The Windows x64 suite and hardware target passed the offline test runner, including 24 assertions, the gesture cases, Fn page restoration and favorite-strip mapping. Run `FarinaBook.exe --self-test` and check its exit code.
- The [installer test](../setup/Test.ps1) ran an isolated English install, an Italian update, the desktop smoke test, negative argument checks, and uninstall with a preservation check for unrelated files.
- The hardware target was rebuilt from the package sources and local dependencies. All seven external files matched the pinned SHA-256 list. The installer contains no precombined USB transport.
- A MacBookPro16,1 on Windows 11 reported frames on a 2008 × 60 panel and trackpad registration in the same process. Win+A opened and dismissed the side panel.

## Remaining limits

Physical reconnection can be slow after sleep. Automatic retries cannot interrupt a pending Windows or USB/IP operation. Other hardware models have not been verified. This release is unsigned. The checks do not certify every driver, dependency or privileged setup path. The current advisory feed and a fresh online hardware installation were not verified in the final run.
