using CatCafe.Server.Application.Users.DTOs;
using CatCafe.Server.Domain.Common;
using CatCafe.Server.Domain.Common.Results;
using CatCafe.Server.Domain.Users.Repositories;

namespace CatCafe.Server.Application.Users.Services;

public class UserService : IUserService
{
    private readonly IUserRepository _userRepository;
    private readonly IUnitOfWork _unitOfWork;

    public UserService(IUserRepository userRepository, IUnitOfWork unitOfWork)
    {
        _userRepository = userRepository;
        _unitOfWork = unitOfWork;
    }

    public Task<Result<AuthResponse>> RegisterAsync(RegisterUserRequest request, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<Result<AuthResponse>> LoginAsync(LoginUserRequest request, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }

    public Task<Result<UserDto>> GetCurrentUserAsync(Guid userId, CancellationToken ct = default)
    {
        throw new NotImplementedException();
    }
}

