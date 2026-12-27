extern alias SchedulingApi;
// The API project of this service is referenced under an alias: the test project also sees the entry points of the
// services started beside it, and each of them is a class named Program.

global using AvailabilityAudit = SchedulingApi::Vairas.Scheduling.Middleware.AvailabilityAudit;
global using ISchedulingActorFactory = SchedulingApi::Vairas.Scheduling.Security.Actors.ISchedulingActorFactory;
global using SchedulingProgram = SchedulingApi::Program;
