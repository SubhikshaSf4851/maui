#nullable enable
using System;
using System.Threading.Tasks;
using Microsoft.Maui.Controls;
using Microsoft.Maui.Controls.Platform;
using Microsoft.Maui.DeviceTests.Stubs;
using Xunit;
using static Microsoft.Maui.DeviceTests.AssertHelpers;

namespace Microsoft.Maui.DeviceTests
{
	public partial class ToolbarTests
	{
		[Theory]
		[InlineData(null)]
		[InlineData("Neighbor badge")]
		public async Task HidingBadgedToolbarItemDoesNotTransferBadge(string? neighborBadge)
		{
			SetupBuilder();
			var badged = new ToolbarItem { Text = "Edit", BadgeText = "2" };
			var neighbor = new ToolbarItem { Text = "Save", BadgeText = neighborBadge };
			var last = new ToolbarItem { Text = "Direct" };
			var page = new ContentPage { ToolbarItems = { badged, neighbor, last } };

			await CreateHandlerAndAddToWindow<WindowHandlerStub>(new Window(new NavigationPage(page)), async handler =>
			{
				var toolbar = GetPlatformToolbar(handler);
				var menu = toolbar.Menu ?? throw new InvalidOperationException("The native toolbar menu is unavailable.");
				ToolbarItemsMatch(handler, badged, neighbor, last);
				var firstId = menu.GetItem(0)!.ItemId;
				await AssertEventually(() => ToolbarExtensions.GetBadgeDrawable(firstId)?.Text == "2");

				badged.IsVisible = false;
				ToolbarItemsMatch(handler, neighbor, last);
				Assert.Equal(firstId, menu.GetItem(0)!.ItemId);
				if (neighborBadge is null)
					Assert.Null(ToolbarExtensions.GetBadgeDrawable(firstId));
				else
					await AssertEventually(() => ToolbarExtensions.GetBadgeDrawable(firstId)?.Text == neighborBadge);

				badged.IsVisible = true;
				ToolbarItemsMatch(handler, badged, neighbor, last);
				await AssertEventually(() => ToolbarExtensions.GetBadgeDrawable(firstId)?.Text == "2");
			});
		}
	}
}
