# Changelog

All notable changes to this project will be documented in this file.

## [4.3.0](https://github.com/klab365/KlabDotnetToolkit/compare/v4.2.0...v4.3.0) (2026-12-21)


### Features

* **messaging:** add PostgreSQL transactional outbox and inbox ([315c202](https://github.com/klab365/KlabDotnetToolkit/commit/315c2023379897ec04d743a9fed157dd71dd5af8))
* **messaging:** add PostgreSQL transactional outbox and inbox ([301a008](https://github.com/klab365/KlabDotnetToolkit/commit/301a0083136e189a939d7523c69b4f3a66f0907f))

## [4.2.0](https://github.com/klab365/KlabDotnetToolkit/compare/v4.1.0...v4.2.0) (2026-12-20)


### Features

* add .NET 11 multi-target support ([d860491](https://github.com/klab365/KlabDotnetToolkit/commit/d860491f8a61f737c229c2092b349db27661a03a))
* add .NET 11 multi-target support ([1430a68](https://github.com/klab365/KlabDotnetToolkit/commit/1430a688e58292e745089c9dedf962feac54524a))
* **messaging:** add PostgreSQL transactional outbox and inbox ([315c202](https://github.com/klab365/KlabDotnetToolkit/commit/315c2023379897ec04d743a9fed157dd71dd5af8))
* **messaging:** add PostgreSQL transactional outbox and inbox ([301a008](https://github.com/klab365/KlabDotnetToolkit/commit/301a0083136e189a939d7523c69b4f3a66f0907f))


### Bug Fixes

* **git:** avoid forcing CRLF for all files ([d44ff23](https://github.com/klab365/KlabDotnetToolkit/commit/d44ff2309a68580ab7cf91dca9608b914197249c))
* **git:** enforce LF line endings ([8bed4bd](https://github.com/klab365/KlabDotnetToolkit/commit/8bed4bd6f1de569a082968aa9e851b6b866d339a))
* **git:** preserve CRLF for C# files ([1c1c7d5](https://github.com/klab365/KlabDotnetToolkit/commit/1c1c7d51ca0ed21dcb681c3d30a99f610e37f8fd))
* **release-please:** exclude merge commits from changelog ([0ecb9f4](https://github.com/klab365/KlabDotnetToolkit/commit/0ecb9f4a536848998201066cbcb1a42c8ecc8887))
* **release-please:** exclude merge commits from changelog ([63a814d](https://github.com/klab365/KlabDotnetToolkit/commit/63a814de2e9be6c83c592868cf859b825a85744a))

## [4.1.0](https://github.com/klab365/KlabDotnetToolkit/compare/v4.0.0...v4.1.0) (2026-10-13)


### Features

* release results and messaging improvements ([4a89c88](https://github.com/klab365/KlabDotnetToolkit/commit/4a89c88964b57b61b61a9336c2304604f03a46ec))
* release results and messaging improvements ([e807e0d](https://github.com/klab365/KlabDotnetToolkit/commit/e807e0d9c67ebb8ff72fefa593252bbf55a6832a))

## [Unreleased]

### Features

* extend result APIs and error metadata
* add dead-letter event queue support and messaging reliability configuration

## Purpose

This file present the software status in form of a "Changelog".

## Scope

This document is valid within the scope of the work for all projects.

## [4.0.0](https://github.com/klab365/KlabDotnetToolkit/compare/v3.1.2...v4.0.0) (2026-10-08)


### ⚠ BREAKING CHANGES

* add Native AOT support across libraries

### Features

* add Native AOT support across libraries ([e99a62e](https://github.com/klab365/KlabDotnetToolkit/commit/e99a62e8347ea3e9673a4a79ecf877a262de29fd))

## [3.1.2](https://github.com/klab365/KlabDotnetToolkit/compare/v3.1.1...v3.1.2) (2026-10-04)


### Bug Fixes

* publish releases with NuGet trusted publishing ([9d9c4aa](https://github.com/klab365/KlabDotnetToolkit/commit/9d9c4aa5ec0eb41f5567dd1371d947e6a692639d))
* publish releases with NuGet trusted publishing ([5ee5454](https://github.com/klab365/KlabDotnetToolkit/commit/5ee545454e02fad6e73a3e2129d241aa81a052ce))

## [3.1.1](https://github.com/klab365/KlabDotnetToolkit/compare/v3.1.0...v3.1.1) (2026-10-04)


### Bug Fixes

* prefix package glob ([f84f628](https://github.com/klab365/KlabDotnetToolkit/commit/f84f628c5817aa465d49bd51afc8e8c77956d3c3))
* publish releases from release please ([edeb72d](https://github.com/klab365/KlabDotnetToolkit/commit/edeb72dcb75c624c767514f3c9ff76c2e0d609cc))
* publish releases from release please ([f1c1e82](https://github.com/klab365/KlabDotnetToolkit/commit/f1c1e82aa3a3c6c125341a92759dbd2464d2fbd4))
* scope release permissions ([37c0c52](https://github.com/klab365/KlabDotnetToolkit/commit/37c0c522d444e40e5a3a07b32252bc04ebd9a824))

## [3.1.0](https://github.com/klab365/KlabDotnetToolkit/compare/v3.0.0...v3.1.0) (2026-10-04)


### Features

* add configurable IEventBusLogger interface for events and commands ([a202346](https://github.com/klab365/KlabDotnetToolkit/commit/a202346ad7c4b7ffd7b212e5df06919ade268677))
* add configurable IEventBusLogger interface for events and commands ([f6b62e5](https://github.com/klab365/KlabDotnetToolkit/commit/f6b62e52d36525575352384ed6da1e2f59b4e83c)), closes [#39](https://github.com/klab365/KlabDotnetToolkit/issues/39)

## 3.0.0

### Added

* Add middleware functionality to the Messaging Library (pre-execution only)

### Changed

* Update Result pattern to change error to an interface and generate a generic Error class.
* Rename Event Library to Messaging Library and update namespaces accordingly.
* **Messaging**: Simplify event handler storage and retrieval in `Mediator` using improved data structures
* **Messaging**: Optimize `FileMessagingLogger`, `MessagingHandlerMediator`, `MessagingModule`, and `MessagingProcessorJob` implementations for clarity and performance

## 2.13.2

### Fixed

* **EventBus**: Fix removal of local event handlers to correctly update the ConcurrentDictionary (Threadsafe)

## 2.13.1

### Fixed

* **JobProcessor**: catch OperationCanceledException in worker task to prevent logging errors on cancellation

## 2.13.0

### Added

* **JobProcessor**: Add comprehensive unit tests for `JobProcessor<T>` using xUnit, NSubstitute, and FluentAssertions

### Changed

* **JobProcessor**: Refactor initialization to start worker task in `Init()` method instead of constructor
  - Worker task now starts only after handler is set, preventing race conditions
  - Improved error handling when jobs are enqueued before initialization

## 2.12.0

### Added

* **Result Extensions**: Add `Do` and `DoAsync` extension methods for Result pattern

## 2.11.1

### Changed

* Unwrap methods now return more detailed error messages including the error details when unwrapping fails

## 2.11.0

### Changed

* Update Results README documentation to reflect removal of implicit operators and provide migration examples

### Breaking Changes

* **Result Pattern**: Removed implicit operators for converting values to `Result<T>` and `Result<T>` to values
  - `Result<string> result = "value"` is no longer supported - use `Result<string> result = Result.Success("value")` instead
  - `string value = result` is no longer supported - use `string value = result.Unwrap()` or `result.Match()` instead
  - These changes improve type safety and make Result usage more explicit
  - Error to Result implicit conversion still remains available

## 2.10.0

### Changed

* Add unwrap and unwrap async methods to ResultExtensions for better error handling
* Refactor event module registration to use AddEventModule method
* Update Error class to not have severity field anymore

## 2.9.0

### Changed

* Update all Readme files to reflect the latest changes in the projects
* ShouldLogEvents property in EventModule is defaulted to false
* Remove Ensure method from Result class

## 2.8.2

### Changed

* Update ResultExtensions functions with Async for non async methods

## 2.8.1

### Changed

* Update ResultExtensions functions with OnFailure

## 2.8.0

### Changed

* Move interface IEvent to abstract class EventBase for common properties

## 2.7.3

### Changed

* Update ResultExtensions functions

## 2.7.2

### Changed

* Update ResultExtensions functions

## 2.7.1

### Changed

* Update some functions in the result extensions

## 2.7.0

### Added

* Add ResultExtensions to the Klab.Toolkit.Results project

## 2.6.0

* Add some implict operators to the Result class
* Remove IResult and IError interfaces, because they are not needed anymore

## 2.5.1

### Changed

* Process Events in the EventBus in sequential order

## 2.5.0

* Changed
  * Process Events in the EventBus in a separate task to avoid blocking processing of events

## 2.4.1

* Remove simple IRequest and IRequestHandler. Every Request must contain a response.

## 2.4.0

* Add StreamRequest to the EventBus
* Remove unessesary function calls of the eventbus

## 2.3.0

* Split Event Module to Abstractions and Implementation
* Update Result to IResult for more flexibility

## 2.2.4

* Make IRequest more compile time safe (better type checking)

## 2.2.3

* Integrate InMemoryMessageQueue to the main Event Project

## 2.2.2

* Add Send Functionality to the Eventbus

## 2.2.1

* Remove unessesary classes, fields, etc.

## 2.2.0

* Add functtionality to the eventbus to register local function as event handler

## 2.1.0

* Optimize Result class (non nullable)
* Add more extension methods

## 2.0.0 - 28.12.2023

### Added

* Created new projects:
  * Klab.Toolkit.Common: Common services and classes
  * Klab.Toolkit.Configuration: Classes for configuration things
  * Klab.Toolkit.DI: Classes for dependency injection
  * Klab.Toolkit.ExtensionMethods: Extension methods for common classes like string, enum, etc.
  * Klab.Toolkit.Results: Classes for results
  * Klab.Toolkit.ValueObjects: Classes for value objects
