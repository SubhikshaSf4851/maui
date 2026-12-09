# Issues fixed during ToolbarItem visibility testing

## Android: badge moves to the next toolbar item after hiding its owner

**Reproduction:** Show a toolbar item with `BadgeText = "2"` beside other primary items. Set that item's `IsVisible` to `false`; its badge previously appeared on the next item.

**Fix:** Android now tracks the badge's original native anchor, removes the badge from that anchor when its item is hidden or replaced, and prevents delayed badge updates from attaching to a different item occupying the reused menu slot. Badge-free replacement items also clear any badge left in the slot.

**Verification:** The user confirmed on Android that the badge text no longer transfers to the next toolbar item. A focused Android device test was added for a three-item toolbar with both unbadged and badged neighbors; its execution has not been confirmed here.

This Android fix does not address the separate report that badge text is missing on iOS/MacCatalyst.
