namespace N3O.Umbraco.Cloud.Platforms.Projects;

public static class PlatformsProjectsConstants {
    public static class FeedbackStatuses {
        public const string Cancelled = "cancelled";
    }

    public static class Webhooks {
        public static class EventTypes {
            public const string CartReservationsUpdated = "cart.reservationsUpdated";
            public const string FeedbackDeleted = "feedback.deleted";
        }

        public static class HookIds {
            public const string ProjectCartReservations = "projectCartReservations";
            public const string ProjectFeedbacks = "projectFeedbacks";
        }
    }
}
