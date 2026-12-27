namespace Vairas.Scheduling.Business.Tests.Infrastructure;

/// <summary>
/// A test object that stands for other services. The services under test do not get the object itself: they get the
/// mocks it offers here, each behind the interface of one client.
/// </summary>
public interface ITestDoubles
{
    IEnumerable<object> Doubles { get; }
}
