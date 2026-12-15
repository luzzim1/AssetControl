using AssetControl.Application.Common;
using AssetControl.Application.DTOs;
using AssetControl.Application.Interfaces.Repositories;
using AssetControl.Application.Interfaces.Services;
using AssetControl.Application.Services;
using AssetControl.Domain.Entities;
using AssetControl.Domain.Exceptions;

namespace AssetControl.UnitTests;

public sealed class ApplicationTests
{
    private sealed record Current(string Id, string Role, Guid? EmployeeId) : ICurrentUser;

    private sealed class AssetReader : IAssetRepository
    {
        public Guid? LastScope { get; private set; }

        public Task<Page<AssetDto>> ListAsync(PageQuery q, Guid? scope, CancellationToken ct)
        {
            LastScope = scope;

            return Task.FromResult(new Page<AssetDto>([], 0, q.Page, q.PageSize));
        }

        public Task<AssetDto?> DetailAsync(Guid id, Guid? scope, CancellationToken ct)
        {
            LastScope = scope;

            return Task.FromResult<AssetDto?>(null);
        }

        public Task<Asset?> FindAsync(Guid id, CancellationToken ct) => throw new NotSupportedException();

        public void Add(Asset asset) => throw new NotSupportedException();

        public Task SaveAsync(
            string a,
            string o,
            string e,
            Guid id,
            CancellationToken ct) =>
            throw new NotSupportedException();
    }

    [Theory]
    [InlineData(0, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 101)]
    public void Pagination_is_bounded(int page, int size) =>
        Assert.Throws<BusinessException>(
            () => new PageQuery
            {
                Page = page,
                PageSize = size
            }.Validate());

    [Fact]
    public void Concurrency_requires_non_empty_valid_version()
    {
        var category = new Category("Notebook");

        Assert.Throws<BusinessException>(() => Concurrency.Check(category, null));
        Assert.Throws<BusinessException>(() => Concurrency.Check(category, "invalid"));
        Assert.Throws<ConflictException>(() => Concurrency.Check(category, Convert.ToBase64String([1, 2, 3])));
    }

    [Fact]
    public async Task Employee_queries_are_scoped_to_linked_identity()
    {
        var employeeId = Guid.NewGuid();
        var reader = new AssetReader();
        var service = new AssetService(reader, null!, null!, new Current("user", Roles.Employee, employeeId));

        await service.ListAsync(new(), default);

        Assert.Equal(employeeId, reader.LastScope);
        await Assert.ThrowsAsync<NotFoundException>(() => service.GetAsync(Guid.NewGuid(), default));
        Assert.Equal(employeeId, reader.LastScope);
    }

    [Fact]
    public async Task Unlinked_employee_gets_empty_scope_instead_of_all_assets()
    {
        var reader = new AssetReader();
        var service = new AssetService(reader, null!, null!, new Current("user", Roles.Employee, null));

        await service.ListAsync(new(), default);

        Assert.Equal(Guid.Empty, reader.LastScope);
    }

    [Fact]
    public async Task Employee_cannot_create_assets_even_outside_controller()
    {
        var service = new AssetService(null!, null!, null!, new Current("user", Roles.Employee, null));

        await Assert.ThrowsAsync<ForbiddenException>(() => service.CreateAsync(null!, default));
    }

    [Fact]
    public async Task Technician_cannot_administer_users_or_audit()
    {
        var current = new Current("user", Roles.Technician, null);

        await Assert.ThrowsAsync<ForbiddenException>(() => new AuthService(null!, current).ListAsync(new(), default));
        await Assert.ThrowsAsync<ForbiddenException>(
            () => new ReportService(null!, current).AuditAsync(new(), default));
    }

    [Fact]
    public async Task Administrator_cannot_remove_own_access()
    {
        var service = new AuthService(null!, new Current("admin", Roles.Administrator, null));

        await Assert.ThrowsAsync<BusinessException>(() => service.UpdateAsync("admin", new(
                "Admin",
                Roles.Technician,
                false,
                null,
                "v"), default));
    }
}
