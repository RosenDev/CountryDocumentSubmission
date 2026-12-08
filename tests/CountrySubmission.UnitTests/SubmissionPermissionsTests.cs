using CountrySubmission.Submissions.Contracts.Models;
using CountrySubmission.Submissions.Domain;
using CountrySubmission.Submissions.Services.Authorization;

namespace CountrySubmission.UnitTests;

public sealed class SubmissionPermissionsTests
{
    [Fact]
    public void Every_workflow_action_belongs_to_exactly_one_role()
    {
        var reviewerActions = Enum.GetValues<WorkflowAction>()
            .Where(action => SubmissionPermissions.IsPermitted(CountryRole.Reviewer, action))
            .ToList();
        var editorActions = Enum.GetValues<WorkflowAction>()
            .Where(action => SubmissionPermissions.IsPermitted(CountryRole.Editor, action))
            .ToList();

        Assert.Equal([WorkflowAction.Approve, WorkflowAction.ReturnForRevision], reviewerActions);
        Assert.Equal(Enum.GetValues<WorkflowAction>().Except(reviewerActions), editorActions);
    }

    [Fact]
    public void Assigned_reviewer_is_treated_only_as_reviewer()
    {
        var userId = Guid.NewGuid();

        Assert.Equal(CountryRole.Reviewer, SubmissionPermissions.GetRole(userId, userId));
        Assert.Equal(CountryRole.Editor, SubmissionPermissions.GetRole(userId, Guid.NewGuid()));
        Assert.Equal(CountryRole.Editor, SubmissionPermissions.GetRole(userId, null));
    }
}
