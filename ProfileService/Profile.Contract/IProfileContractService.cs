using Microsoft.AspNetCore.Http;
using Profile.Application.Models.Profile;

namespace Profile.Contract;

public interface IProfileContractService
{
    public Task<ProfileModel> GetProfileByUserIdAsync(Guid userId, CancellationToken cancellationToken = default);

    public Task<Result<ProfileModel>> GetMyProfileAsync(CancellationToken cancellationToken = default);
}
