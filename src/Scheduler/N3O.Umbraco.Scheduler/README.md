# N3O.Umbraco.Scheduler

Runs work in the background on Hangfire. A job is a request handled through the mediator, so the
same command runs identically whether it is invoked inline or enqueued, and `IBackgroundJob`
enqueues one immediately or schedules it for an instant or a delay.

Everything here depends on the Umbraco connection string, which is where Hangfire stores its jobs.
With no connection string nothing is registered at all — no servers, no dashboard — and enqueuing
will fail rather than run inline.

There are two queues, default and long jobs, each served by its own Hangfire server with its own
worker count. Putting a slow job on the long jobs queue is what keeps it from occupying the workers
that short jobs need.

A recurring job declares itself with `[RecurringJob]`, giving a name and a cron expression, and is
registered at startup; recurring jobs that no longer exist in code are removed, so a renamed job
does not leave its old schedule running. A command marked `[RunsWhereQueued]` must execute on the
instance that enqueued it: when a worker on another instance picks it up it is proxied over HTTP to
the originating one, identified by machine name and version, rather than run locally.

The Hangfire dashboard is mounted inside the back office and requires access to the settings
section.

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

Both worker counts default to one, so jobs run one at a time per queue until they are raised; raise
them past what the database can take and the contention moves into SQL Server.

## Dependency changes

When something changes that other things hold a copy of, the code that changed it calls
`IDependencyChanges.Raise` with a `DependencyReference`: a kind (a `DependencyKind` lookup, which
any package can add by implementing `IDependencyKinds`) and an id. Raising only enqueues a job, so it
is cheap enough to call from a change feed or a notification handler.

The job runs every `IDependentHandler` that can handle the reference, then asks every
`IDependentFinder` that can find for it which references depend on it, and enqueues the same job for
each of them. Handlers and finders are registered automatically. A handler should only enqueue its
own idempotent work, because a reference can be handled more than once.

A dependent that is already on the path that led to it is skipped, so a cycle stops, and the chain
stops four levels below the reference that was raised. Dependents are found when the job runs,
from what each finder reads at that moment; nothing about dependencies is stored.

Publishing, unpublishing or trashing a page raises a change for it, so the pages that pick it are
re-indexed. A publish counts as a change only when the page's published name and values, in any
culture, differ from its last publish; a fingerprint of them is kept in the entity store for that,
and removed when the page is unpublished, trashed or deleted. The page's own handlers (indexing it,
or removing it from the index) have already run by then, so the job only follows its dependents:
the published pages whose published values pick it. A pick saved only to a page's draft does not
make it a dependent.

A change raised but never enqueued, because enqueuing failed, is not retried. Whatever held a copy
is brought up to date by its next change or by re-running its own job.
