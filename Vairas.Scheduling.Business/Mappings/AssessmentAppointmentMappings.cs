namespace Vairas.Scheduling.Business.Mappings;

public static class AssessmentAppointmentMappings
{
    public static AssessmentAppointmentDto ToDto(this AssessmentAppointment x)
    {
        return new(x.Id, x.SchoolId, x.Status, x.Revision, x.StartsAt, x.EndsAt);
    }
}
