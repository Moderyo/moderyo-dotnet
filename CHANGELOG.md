# Changelog

All notable changes to the Moderyo .NET SDK will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [2.0.7] - 2026-02-17

### Added
- Full async/await API (`ModerateAsync`, `ModerateBatchAsync`)
- ASP.NET Core middleware integration (`UseModeryo`)
- Dependency injection support (`AddModeryo`)
- Automatic retry with exponential backoff
- Rate limiting handling with `RateLimitException.RetryAfter`
- Batch moderation with `ModerateBatchAsync`
- Policy engine support (`PolicyDecision`)
- 27 safety categories with category scores
- .NET 7.0, 8.0, 9.0 multi-target support
- Symbol packages (`.snupkg`) for debugging

### Changed
- `IsBlocked` and `IsFlagged` are now properties (not methods)
- `PolicyDecision.DecisionValue` replaces `.Decision`

## [0.2.0] - 2026-02-14

### Added
- Initial public release
- Basic moderation API
- ASP.NET Core middleware
