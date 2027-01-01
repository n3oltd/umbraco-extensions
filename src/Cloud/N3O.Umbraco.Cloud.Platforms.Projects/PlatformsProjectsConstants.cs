using System.Collections.Generic;

namespace N3O.Umbraco.Cloud.Platforms.Projects;

public static class PlatformsProjectsConstants {
    public const string BackOfficeApiName = "ProjectsBackOffice";

    public static class FeedbackStatuses {
        public const string Cancelled = "cancelled";
    }

    public static class Webhooks {
        public static class EventTypes {
            public const string CartReservationsUpdated = "cart.reservationsUpdated";
            public const string FeedbackCancelled = "feedback.cancelled";
            public const string FeedbackCompleted = "feedback.completed";
            public const string FeedbackCreated = "feedback.created";
            public const string FeedbackDeleted = "feedback.deleted";
            public const string FeedbackInstructed = "feedback.instructed";
            public const string FeedbackUninstructed = "feedback.uninstructed";
            public const string FeedbackUpdated = "feedback.updated";

            public static readonly IReadOnlyList<string> Feedbacks = [
                FeedbackCancelled,
                FeedbackCompleted,
                FeedbackCreated,
                FeedbackDeleted,
                FeedbackInstructed,
                FeedbackUninstructed,
                FeedbackUpdated
            ];
        }

        public static class HookIds {
            public const string ProjectCartReservations = "projectCartReservations";
            public const string ProjectFeedbacks = "projectFeedbacks";
        }
    }
}
