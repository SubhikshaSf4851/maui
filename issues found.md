# Issues found during ToolbarItem visibility testing

## 1. Empty file image source throws on iOS/MacCatalyst

**Observed:** An `ArgumentNullException` from `UIKit.UIImage.FromBundle` while creating a secondary toolbar action. The reported stack passes through `GetPlatformMenuImage` and `CreateSecondaryPlatformAction` to `GetPlatformImage` in `src/Core/src/ImageSources/iOS/ImageSourceExtensions.cs`.

**Cause:** A non-null `FileImageSource` can have a null or empty `File`. Previously, `GetPlatformImage` passed the resulting null/empty bundle name to `UIImage.FromBundle`, which throws instead of returning no image. A conditional expression such as `IconImageSource = withIcon ? "shopping_cart.png" : null` can also select the string-to-`ImageSource` conversion and produce an empty `FileImageSource` rather than a null image source.

**Minimal reproduction:** On iOS or MacCatalyst, put `new ToolbarItem { Text = "Action", Order = ToolbarItemOrder.Secondary, IconImageSource = new FileImageSource() }` in a `NavigationPage` toolbar and open the page. No tap is needed.

**Expected:** The action renders without an icon; an empty filename must not crash the page.

**Status:** A local, uncommitted guard in `src/Core/src/ImageSources/iOS/ImageSourceExtensions.cs` returns null for a null or empty filename. The local iOS/MacCatalyst device test in `src/Core/tests/DeviceTests/Services/ImageSource/FileImageSourceServiceTests.iOS.cs` covers both values. This note does not claim that the test was run or that the fix has shipped.

## 2. Initially visible Save action looks disabled

**Observed:** In the screenshot supplied on December 9, 2026 at 17:23:06, the Sandbox `NavigationPage` shows the initially visible **Save** toolbar action with pale gray text. The primary **Edit** and secondary **Archive** visibility switches are both off. The page also displays `Last action: Save (1 clicks)`.

**Expected:** Save should be visible and visually identifiable as an enabled action from the initial state, and remain available as other toolbar items change visibility.

**Evidence and uncertainty:** `src/Controls/samples/Controls.Sample.Sandbox/MainPage.xaml` declares Save as a primary `ToolbarItem` without setting `IsEnabled` to false. The screenshot's click count indicates Save was clicked at least once, so the gray appearance **does not establish that it is actually disabled**. Additional Mac screenshots show Save gray on initial presentation but green after a visibility toggle. The cause remains unverified; compare the native enabled state and appearance before and after toggling Edit and Archive, ideally on both NavigationPage and Shell.

## 3. Toolbar icons flicker when returning on Mac

**Reported:** Toolbar icons flicker on Mac after navigating away from the Sandbox toolbar page and coming back. The page has a **Test visibility while away** action that pushes another page and a **Return to toolbar cases** action that pops it; use this sequence to check whether it reproduces the reported behavior.

**Expected:** Returning to the toolbar page should restore the icons without visible flicker.

**Status:** User-reported visual behavior; no recording, timing, frequency, or root cause has been verified here. Check whether it occurs on MacCatalyst with `NavigationPage`, Shell, or both, and whether it affects Save, Edit after its icon is added, or other toolbar icons. Record the exact navigation sequence and a short video if reproducible before attributing it to the visibility change.

## 4. Badge text does not appear on iOS or Mac

**Reported:** After setting `ToolbarItem.BadgeText`, the badge text is not visible on iOS and MacCatalyst.

**Reproduction to check:** In the Sandbox, show **Edit**, then tap **Update text and Edit icon/badge**. The sample sets Edit's icon to `shopping_cart.png` and `BadgeText` to `"2"`. Check the toolbar on iOS and MacCatalyst, including the OS version. The toolbar API documents native badges only on iOS/MacCatalyst 26 or later; missing badges on earlier versions are expected behavior, not evidence of this defect.

**Expected:** On supported OS versions, Edit shows its own `"2"` badge while visible. **Status:** User-reported; the affected OS versions and native badge state have not been independently checked.

## 5. Hidden item's badge text appears on the next toolbar item

**Reported:** Setting `IsVisible` to `false` on a toolbar item with badge text makes the badge text appear on the next toolbar item.

**Reproduction to check:** In the Sandbox, show **Edit**, tap **Update text and Edit icon/badge** to set Edit's badge to `"2"`, then hide Edit using **Show bound primary (Edit)**. Inspect **Save**, the remaining primary action. Repeat after showing Edit again, and compare `NavigationPage` and Shell on iOS/MacCatalyst.

**Expected:** Hiding Edit removes its native action and badge; Save must not inherit Edit's badge. **Android status:** The user confirmed the local Android fix resolves the badge transfer; see [issues fixed.md](./issues%20fixed.md). The iOS/MacCatalyst report is separate and is not addressed by this Android change.
