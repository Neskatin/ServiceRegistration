# Change Log - ServiceRegistration

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](http://keepachangelog.com/)
and this project adheres to [Semantic Versioning](http://semver.org/).

## [Unreleased]

## [2.0.0] - 2026-12-27

### Added

- `SecureHive.ServiceRegistration` is now marked as compatible with trimming and Native AOT.

### Changed

- **Breaking:** `SecureHive.ServiceRegistration` now targets .NET 11 instead of .NET Standard 2.0.
- `SecureHive.ServiceRegistration` now includes the source generator, so a single package reference is enough.

### Removed

- **Breaking:** The separate `SecureHive.ServiceRegistration.Generators` package is no longer published. Remove its reference when upgrading.
- The `Microsoft.Extensions.DependencyInjection.Abstractions` package dependency, which is now part of .NET 11.

### Fixed

- Generated registrations now compile in projects that do not import `Microsoft.Extensions.DependencyInjection` globally, such as console apps.

## [1.0.0] - 2026-12-22

### Added

- Initial release of the `SecureHive.ServiceRegistration` attributes package.
- Initial release of the `SecureHive.ServiceRegistration.Generators` source generator package.
- Attribute-based service registration through `[ServiceRegistration]`.
- Convention-based module registration through `[ServiceRegistrationModule]`.
- Generated `AddServiceRegistrations()` extension method for explicitly attributed services.
- Generated module extension methods with filters for assignability, implemented interface, namespace, and class name.
- Registration modes for explicit service types, self registration, implemented interfaces, and self-with-interface forwarding.
- Named service registration using .NET keyed DI methods.
- Custom module registration callbacks for scenarios such as minimal API endpoint mapping.
- Constructor generation for `[Inject]` properties on partial classes, including inherited injected properties and type overrides.
- Sample minimal API application demonstrating service registration, named registrations, constructor injection, and endpoint mapping.
