extern alias SchoolTests;
// The test environment of School Management, which starts Authentication, User Management and School Management.
// Compiled only when the sources of those services stand beside this repository.

global using SchoolEnvironment = SchoolTests::Vairas.SchoolManagement.Tests.Infrastructure.IntegrationEnvironment;
