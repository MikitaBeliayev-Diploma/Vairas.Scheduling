namespace Vairas.Scheduling.Integrations;

/// <summary>What the owner of a rule scope answers about it.</summary>
public sealed record RuleScopeResponse(
    bool Allowed,
    Guid SchoolId,
    Guid ActorUserId,
    string ScopeKind,
    Guid? ScopeResourceId
)
{
    /// <summary>Whether the owner allowed exactly the scope that was asked about.</summary>
    public bool Confirms(PublishSchedulingRuleCommand request, SchedulingActor actor)
    {
        return Allowed
            && SchoolId == request.SchoolId
            && ActorUserId == actor.UserId
            && ScopeKind == request.ScopeKind
            && ScopeResourceId == request.ScopeResourceId;
    }
}
