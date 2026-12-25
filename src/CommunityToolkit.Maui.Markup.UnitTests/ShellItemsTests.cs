using CommunityToolkit.Maui.Markup.UnitTests.Base;
using NUnit.Framework;
using static CommunityToolkit.Maui.Markup.ShellItems;

namespace CommunityToolkit.Maui.Markup.UnitTests;

class ShellItemsTests : BaseMarkupTestFixture
{
	[Test]
	public void ShellContentFor_InATabBar_GivesTheTabItsTitleIconAndBadge()
	{
		// Act
		var tab = new TabBar().Items(ShellContentFor<ContentPage>("Settings", "settings.png", "settings").BadgeText("1")).Items[0];

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(tab.Title, Is.EqualTo("Settings"));
			Assert.That(((FileImageSource)tab.Icon).File, Is.EqualTo("settings.png"));
			Assert.That(tab.BadgeText, Is.EqualTo("1"));
			Assert.That(tab.Items[0].Route, Is.EqualTo("settings"));
		}
	}

	[Test]
	public void ShellContentFor_WithoutArguments_SetsOnlyTheTemplate()
	{
		// Act
		var content = ShellContentFor<ContentPage>();

		// Assert
		using (Assert.EnterMultipleScope())
		{
			Assert.That(content.IsSet(BaseShellItem.TitleProperty), Is.False);
			Assert.That(content.IsSet(BaseShellItem.IconProperty), Is.False);
			Assert.That(content.IsSet(ShellContent.ContentTemplateProperty), Is.True);
		}
	}
}