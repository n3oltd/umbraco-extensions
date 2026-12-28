# N3O.Umbraco.Scheduler

Runs work in the background on Hangfire. A job is a request handled through the mediator, so the
same command runs the same way inline or queued. `IBackgroundJob` queues one now or schedules it for
later, and `[RecurringJob]` gives one a name and a cron expression. `[RunsWhereQueued]` gives the
instance that queued a job about ten minutes to run it before any other can.

Jobs are stored in the Umbraco database, so it needs the Umbraco connection string. Slow jobs belong
on the long jobs queue, which has workers of its own. The Hangfire dashboard is in the back office,
for users with access to the settings section.

```json
{
  "N3O": {
    "Scheduler": {
      "DefaultWorkerCount": 1,
      "LongJobsWorkerCount": 1,
      "JobTimeoutMinutes": 30
    }
  }
}
```

The two worker counts are how many jobs run at once on each queue. The values shown are the
defaults.
