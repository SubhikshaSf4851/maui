# ToolbarItem visibility implementation — dotnet/maui#3701

## Issue and intended behavior

[dotnet/maui#3701](https://github.com/dotnet/maui/issues/3701) requests a bindable `ToolbarItem.IsVisible` property, defaulting to `true`, so an item can be shown or hidden without manually changing a page's `ToolbarItems` collection. The issue is open, labeled `area-controls-toolbar` and `proposal/open`, and is in the `.NET 12 Planning` milestone. Comments describe a practical failure of the remove/re-add workaround: after removal, an item's binding can stop updating, preventing it from becoming visible again. This is a new API/feature for `main`, not a .NET 11 servicing change.

## Local implementation examined

The working tree was clean at the time of this analysis. The current `Net12-Toolbar-IsVisibleProperty` branch has two commits beyond local `main` (`20ec730743`): `95455b53ca` ("Implement ToolbarItem IsVisible") and `010e56d045` ("Added tests"). The changes span ten files; there are no uncommitted code changes.

- [`ToolbarItem.cs`](src/Controls/src/Core/Toolbar/ToolbarItem.cs) adds public `IsVisibleProperty` and `IsVisible`, with a `true` default. The XML documentation states that hiding an item leaves it in its owning collection.
- [`Toolbar.cs`](src/Controls/src/Core/Toolbar/Toolbar.cs) tracks items on Android and Windows, including hidden ones. Visibility changes dispatch a `ToolbarItems` remap to the handler, guarded against a replaced handler or an item that is no longer tracked. Tracking is cleared when handlers change and refreshed when the menu is rebuilt.
- [`Toolbar.Android.cs`](src/Controls/src/Core/Toolbar/Toolbar.Android.cs) passes only visible items to the native menu update while retaining subscriptions to hidden items. Its separate visibility listener triggers a remap; disposal uses the last rendered item list.
- [`Toolbar.Windows.cs`](src/Controls/src/Core/Toolbar/Toolbar.Windows.cs) rebuilds the command bar from visible items and uses that list when determining labels. It still listens for changes to hidden items so they can be shown again.
- iOS/MacCatalyst renderers in [`NavigationRenderer.cs`](src/Controls/src/Core/Compatibility/Handlers/NavigationPage/iOS/NavigationRenderer.cs), [`ShellPageRendererTracker.cs`](src/Controls/src/Core/Compatibility/Handlers/Shell/iOS/ShellPageRendererTracker.cs), and [`NavigationViewHandlerToolbarHelper.cs`](src/Controls/src/Core/Platform/iOS/NavigationViewHandlerToolbarHelper.cs) omit hidden primary and secondary actions but continue observing their property changes. Visibility changes rebuild the native toolbar, including the overflow button; the NavigationPage renderer coalesces queued updates.

The intended usage is `<ToolbarItem IsVisible="{Binding CanShowAction}" Text="Action" />` inside a page's `ToolbarItems`. The logical item remains owned by the page while its native command appears or disappears as the binding changes.

## Tests and verification

- [`ToolbarItemTests.cs`](src/Controls/tests/Core.UnitTests/ToolbarItemTests.cs) tests the default value, repeated binding changes, retained parent/binding context, and absence of collection-change notifications.
- [`ToolbarTests.cs`](src/Controls/tests/DeviceTests/Elements/Toolbar/ToolbarTests.cs) exercises primary and secondary native commands through a `NavigationPage` on non-iOS/MacCatalyst targets, toggling hidden → shown → hidden → shown.
- [`ToolbarTests.iOS.cs`](src/Controls/tests/DeviceTests/Elements/Toolbar/ToolbarTests.iOS.cs) checks native primary and overflow buttons for both `NavigationPage` and `Shell` on iOS/MacCatalyst with the same repeated toggles. Existing derived toolbar test fixtures may run the NavigationPage case against additional handler variants.
- `git diff --check main...HEAD` passed. No unit, device, build, or API-analyzer tests were run for this documentation-only analysis; platform behavior is therefore **implemented and tested in source, not runtime-verified here**.

## Follow-up before considering the feature complete

1. **Public API inventory:** The three `ToolbarItem.IsVisible` API entries are now recorded in the Controls `PublicAPI.Unshipped.txt` files under [`src/Controls/src/Core/PublicAPI/`](src/Controls/src/Core/PublicAPI/) for net, Android, iOS, MacCatalyst, and Windows. Validate the entries against the selected branch's API analyzer before shipping.
2. **Run targeted validation:** Run the `ToolbarItemTests` unit test and the toolbar device tests on the relevant Android, Windows, and iOS/MacCatalyst devices or simulators. A clean diff alone does not establish that the native commands render and update correctly.
3. **Additional coverage worth considering:** The new non-Apple device test uses `NavigationPage`, not `Shell`; an Android/Windows Shell visibility test and a handler/item replacement test would specifically exercise subscriptions and remapping on those paths. These are coverage gaps, not confirmed defects.

This document records the implementation as found; it does not claim that the feature has shipped or that all platform checks pass.

## Sandbox manual test page

The current Sandbox [`MainPage.xaml`](src/Controls/samples/Controls.Sample.Sandbox/MainPage.xaml) hosts primary **Edit**, **Save**, and **Direct** items plus secondary **Archive**. Save starts visible; Edit and Archive have visibility bindings, and Direct is toggled in C#. The page offers a NavigationPage/Shell host switch, delayed hiding of Archive, enabled-state and metadata controls, navigation-bar visibility, and a push/pop test. It is not the earlier tabbed scenario page.

For badge validation on iOS/MacCatalyst 26 or later, show Edit and tap **Update text and Edit icon/badge**. This sets Edit's badge text to `"2"`. Check that the badge appears on Edit, then hide Edit and verify that the `"2"` badge disappears rather than appearing on Save. Repeat after restoring Edit and on both hosts. The user reports that badge text is missing on iOS/Mac and transfers to the next toolbar item when the badged item is hidden; see [`issues found.md`](./issues%20found.md) for reproduction details and verification gaps. No device result is claimed here.
