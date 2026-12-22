using WebVella.Erp.Api;
using WebVella.Erp.Api.Models;

namespace WebVella.Erp.Tests.Api.Models;

public class ErpUserTests
{
	[Fact]
	public void Constructor_InitializesDefaults()
	{
		ErpUser user = new ErpUser();

		Assert.Equal(Guid.Empty, user.Id);
		Assert.Equal(string.Empty, user.Username);
		Assert.Equal(string.Empty, user.Email);
		Assert.Equal(string.Empty, user.Password);
		Assert.Equal(string.Empty, user.FirstName);
		Assert.Equal(string.Empty, user.LastName);
		Assert.True(user.Enabled);
		Assert.True(user.Verified);
	}

	[Fact]
	public void Constructor_InitializesOptionalValuesAsEmpty()
	{
		ErpUser user = new ErpUser();

		Assert.Null(user.Image);
		Assert.Null(user.LastLoggedIn);
		Assert.Null(user.Preferences);
		Assert.Equal(default, user.CreatedOn);
	}

	[Fact]
	public void Constructor_StartsWithEmptyRoles()
	{
		ErpUser user = new ErpUser();

		Assert.NotNull(user.Roles);
		Assert.Empty(user.Roles);
	}

	[Fact]
	public void IsAdmin_WithoutRoles_ReturnsFalse()
	{
		ErpUser user = new ErpUser();

		Assert.False(user.IsAdmin);
	}

	[Fact]
	public void IsAdmin_WithAdministratorRole_ReturnsTrue()
	{
		ErpUser user = new ErpUser();
		user.Roles.Add(new ErpRole { Id = SystemIds.AdministratorRoleId });

		Assert.True(user.IsAdmin);
	}

	[Fact]
	public void IsAdmin_WithOtherRoleOnly_ReturnsFalse()
	{
		ErpUser user = new ErpUser();
		user.Roles.Add(new ErpRole { Id = SystemIds.GuestRoleId });

		Assert.False(user.IsAdmin);
	}

	[Fact]
	public void IsAdmin_WithAdministratorAmongOtherRoles_ReturnsTrue()
	{
		ErpUser user = new ErpUser();
		user.Roles.Add(new ErpRole { Id = SystemIds.GuestRoleId });
		user.Roles.Add(new ErpRole { Id = SystemIds.AdministratorRoleId });

		Assert.True(user.IsAdmin);
	}

	[Fact]
	public void IsAdmin_IsComputedFromRoles()
	{
		ErpUser user = new ErpUser();
		Assert.False(user.IsAdmin);

		user.Roles.Add(new ErpRole { Id = SystemIds.AdministratorRoleId });

		Assert.True(user.IsAdmin);
	}
}