using AssetControl.Application.DTOs;

namespace AssetControl.API.Authentication;

public sealed record SessionResponse(DateTimeOffset ExpiresAt, UserDto User);
