namespace Shefaa.Services.Common;

/// <summary>Requested item does not exist or is not visible to the caller (HTTP 404).</summary>
public class NotFoundException(string message = "Resource not found.") : Exception(message) { }

/// <summary>Caller is authenticated but not allowed to do this (HTTP 403).</summary>
public class ForbiddenException(string message = "Forbidden.") : Exception(message) { }

/// <summary>Request conflicts with current state, e.g. a duplicate (HTTP 409).</summary>
public class ConflictException(string message = "Conflict.") : Exception(message) { }

/// <summary>A business rule rejected the request (HTTP 400).</summary>
public class BusinessRuleException(string message = "Business rule violated.") : Exception(message) { }

/// <summary>Credentials or token are missing or invalid (HTTP 401).</summary>
public class UnauthorizedException(string message = "Unauthorized.") : Exception(message) { }
