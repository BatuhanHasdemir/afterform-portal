# Administrator workflow

The existing review desk uses the ASP.NET Core list, detail and status endpoints in `DemoHttp.cs`. The active administrator role is required independently for each call. Artists receive 403 from those routes and 404 when looking up a foreign demo through the shared detail or audio endpoint.

Count and page queries share a repeatable-read snapshot. The SQL query scopes ownership before applying filters and uses the persisted Turkish numeric sort key with UUID as the tie-breaker. Search folds title and artist display name and escapes SQL LIKE wildcards so percent and underscore stay literal. The review request validates the existing status vocabulary and optional note. Blank, null and omitted notes clear the saved note. Each successful update saves status, note, UTC timestamp and optimistic revision together. A conflict discards the stale tracked entity and tries again from the latest row, preserving the contract's last-completed-update policy. The frontend renders the returned saved state.

See `MediaHttpTests.cs` for role, ordering, search, simultaneous decisions and version increments, and `media.spec.js` for the Chrome workflow.
