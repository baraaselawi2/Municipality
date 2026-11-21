using System;
using Municipality.Organizations;
using Shouldly;
using Volo.Abp;
using Xunit;

namespace Municipality.Domain.Organizations;

/* Entity invariants need no database and no ABP service, so they are plain unit tests. */
public class OrganizationTests
{
    private static readonly Guid Id = Guid.Parse("5a2c8b1e-9a3f-4b0c-8d6e-1f2a3b4c5d6e");

    [Fact]
    public void A_Ministry_Must_Not_Have_A_Parent()
    {
        var ministry = new Organization(Guid.NewGuid(), "Ministry of Municipalities", OrganizationType.Ministry);

        ministry.Type.ShouldBe(OrganizationType.Ministry);
        ministry.ParentOrganizationId.ShouldBeNull();
        ministry.IsActive.ShouldBeTrue();

        var governorate = new Organization(Guid.NewGuid(), "Governorate", OrganizationType.Governorate, ministry);

        var exception = Should.Throw<UserFriendlyException>(
            () => ministry.ChangeTypeAndParent(OrganizationType.Ministry, governorate));

        exception.Code.ShouldBe(MunicipalityDomainErrorCodes.OrganizationMinistryMustNotHaveParent);
    }

    [Fact]
    public void A_Governorate_Rejects_A_Non_Ministry_Parent()
    {
        var ministry = new Organization(Guid.NewGuid(), "Ministry of Municipalities", OrganizationType.Ministry);
        var governorate = new Organization(Guid.NewGuid(), "Alei Governorate", OrganizationType.Governorate, ministry);

        var exception = Should.Throw<UserFriendlyException>(() =>
            new Organization(Guid.NewGuid(), "Second Governorate", OrganizationType.Governorate, governorate));

        exception.Code.ShouldBe(MunicipalityDomainErrorCodes.OrganizationParentTypeMismatch);
    }

    [Fact]
    public void A_Municipality_Rejects_A_Non_Governorate_Parent()
    {
        var ministry = new Organization(Guid.NewGuid(), "Ministry of Municipalities", OrganizationType.Ministry);

        var exception = Should.Throw<UserFriendlyException>(() =>
            new Organization(Guid.NewGuid(), "Amman First", OrganizationType.Municipality, ministry));

        exception.Code.ShouldBe(MunicipalityDomainErrorCodes.OrganizationParentTypeMismatch);
    }

    [Fact]
    public void A_Municipality_Requires_A_Parent()
    {
        var exception = Should.Throw<UserFriendlyException>(
            () => new Organization(Guid.NewGuid(), "Amman First", OrganizationType.Municipality));

        exception.Code.ShouldBe(MunicipalityDomainErrorCodes.OrganizationParentRequired);
    }

    [Fact]
    public void An_Inactive_Parent_Cannot_Receive_A_New_Child()
    {
        var ministry = new Organization(Guid.NewGuid(), "Ministry", OrganizationType.Ministry);
        var governorate = new Organization(Guid.NewGuid(), "Governorate", OrganizationType.Governorate, ministry);
        governorate.Deactivate();

        var exception = Should.Throw<UserFriendlyException>(
            () => new Organization(Guid.NewGuid(), "Municipality", OrganizationType.Municipality, governorate));

        exception.Code.ShouldBe(MunicipalityDomainErrorCodes.OrganizationParentInactive);
    }

    [Fact]
    public void Name_Length_Is_Enforced()
    {
        Should.Throw<ArgumentException>(
            () => new Organization(Id, new string('m', OrganizationConsts.NameMaxLength + 1),
                OrganizationType.Ministry));

        Should.Throw<ArgumentException>(() => new Organization(Id, " ", OrganizationType.Ministry));

        var organization = new Organization(Id, "Ministry", OrganizationType.Ministry);
        Should.Throw<ArgumentException>(() => organization.ChangeName(""));
    }

    [Fact]
    public void ChangeParent_Keeps_The_Existing_Type()
    {
        var first = new Organization(Guid.NewGuid(), "Ministry One", OrganizationType.Ministry);
        var second = new Organization(Guid.NewGuid(), "Ministry Two", OrganizationType.Ministry);
        var governorate = new Organization(Guid.NewGuid(), "Governorate", OrganizationType.Governorate, first);

        governorate.ChangeParent(second);

        governorate.Type.ShouldBe(OrganizationType.Governorate);
        governorate.ParentOrganizationId.ShouldBe(second.Id);
    }

    [Fact]
    public void Activate_And_Deactivate_Only_Move_IsActive()
    {
        var organization = new Organization(Id, "Ministry", OrganizationType.Ministry);

        organization.Deactivate();
        organization.IsActive.ShouldBeFalse();

        organization.Activate();
        organization.IsActive.ShouldBeTrue();
    }
}
