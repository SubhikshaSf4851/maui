using System;
using System.Threading.Tasks;
using Microsoft.Maui.DeviceTests.Stubs;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Xunit;
using static Microsoft.Maui.DeviceTests.AssertHelpers;

namespace Microsoft.Maui.DeviceTests
{
	public partial class TimePickerHandlerTests
	{
		[Theory]
		[InlineData(false)]
		[InlineData(true)]
		public async Task IsOpenTracksPopupClosure(bool closeFromCode)
		{
			var timePicker = new TimePickerStub
			{
				Time = TimeSpan.FromHours(10),
				Width = 200,
				Height = 50
			};

			await AttachAndRun(timePicker, async handler =>
			{
				var platformView = handler.PlatformView;

				try
				{
					timePicker.IsOpen = true;
					handler.UpdateValue(nameof(ITimePicker.IsOpen));

					await AssertEventually(() =>
					{
						foreach (var openPopup in VisualTreeHelper.GetOpenPopupsForXamlRoot(platformView.XamlRoot))
						{
							if (openPopup.Child is TimePickerFlyoutPresenter)
								return true;
						}

						return false;
					});

					var popup = Assert.Single(VisualTreeHelper.GetOpenPopupsForXamlRoot(platformView.XamlRoot),
						popup => popup.Child is TimePickerFlyoutPresenter);
					if (closeFromCode)
					{
						timePicker.IsOpen = false;
						handler.UpdateValue(nameof(ITimePicker.IsOpen));
					}
					else
					{
						popup.IsOpen = false;
					}

					await AssertEventually(() => !popup.IsOpen && !timePicker.IsOpen);
				}
				finally
				{
					foreach (var popup in VisualTreeHelper.GetOpenPopupsForXamlRoot(platformView.XamlRoot))
					{
						if (popup.Child is TimePickerFlyoutPresenter)
							popup.IsOpen = false;
					}
				}
			});
		}

		TimePicker GetNativeTimePicker(TimePickerHandler timePickerHandler) =>
			timePickerHandler.PlatformView;

		async Task ValidateTime(ITimePicker timePickerStub, Action action = null)
		{
			var actual = await GetValueAsync(timePickerStub, handler =>
			{
				var native = GetNativeTimePicker(handler);
				action?.Invoke();

				return native.Time.ToString();
			});

			var expected = timePickerStub.ToFormattedString();

			bool condition = actual.StartsWith(expected);

			Assert.True(condition);
		}
	}
}