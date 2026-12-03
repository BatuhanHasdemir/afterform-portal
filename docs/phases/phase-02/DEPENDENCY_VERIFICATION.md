# Phase 2 dependency verification

| Component | Verified selection and source |
|---|---|
| SDK | **10.0.404**, exact via `global.json`, with roll-forward disabled. The Linux SDK image supplied the approved version. The host had 10.0.401. An isolated Windows ZIP timed out after a partial download. Verification proceeded with the exact Linux SDK without changing the host SDK. [Microsoft release metadata](https://builds.dotnet.microsoft.com/dotnet/release-metadata/10.0/releases.json) |
| Runtime | **10.0.15**. Running `dotnet --list-runtimes` in the pinned runtime image reported Microsoft.AspNetCore.App and Microsoft.NETCore.App 10.0.15. |
| EF and Identity | Core, Relational, Design, Identity EF and local `dotnet-ef` **10.0.15**. The central references and per-project lock files capture the resolved graph. All three projects passed a clean locked restore and Release build. |
| Oracle EF provider | `MySql.EntityFrameworkCore` **10.0.12** and `MySql.Data` **26.10.0**. The net10.0 package group accepts the Microsoft EF version, and actual provider migrations and runtime SQL were exercised. [NuGet provider manifest](https://www.nuget.org/packages/MySql.EntityFrameworkCore/10.0.12) |
| MySQL | Official image tag **8.4.13.1**, with the server executable reporting **8.4.13**. [MySQL Official Image](https://hub.docker.com/_/mysql) |
| Compose | **5.5.1**, with Linux Docker engine **29.8.0** on x86_64. Compose configuration, dependency health checks and service startup were exercised. [Compose release](https://github.com/docker/compose/releases/tag/v5.5.1) |
| ICU | Linux pinned Noble image, ICU **74.2-1ubuntu3.1**, observed with `dpkg-query -W libicu74`. Tests exercise full Unicode root lowercasing and Turkish numeric title keys with MySQL. |

## Image manifests

`docker buildx imagetools inspect` resolved all three approved tags. The multi-platform digests are in the Dockerfile and Compose file. Linux amd64 is the executed target.

| Image | Index SHA-256 | Linux amd64 manifest SHA-256 |
|---|---|---|
| `mcr.microsoft.com/dotnet/sdk:10.0.404-noble` | `8c6edfb26c85153f236d26efebd9ad349aec403583f343f201ee67838b23658d` | `cd28130a4da76d2dc11c360b6d9f18c673d6fe15252f91c073ba358a1318cfb0` |
| `mcr.microsoft.com/dotnet/aspnet:10.0.15-noble` | `aac50ceef10391e78a899e3d2ccd00bbafa2dcb56ccf4586cbccf00edb84fc21` | `f7b58ba6e8f2cbe11c3cb58e8a5f5f2a077834095e24f21e6eb969ab4f9eb4bf` |
| `mysql:8.4.13.1` | `8c233bad33d520a7aae1c1e619c3a9775f4a1ba2d463d692fada04ec7f40be00` | `f0c7a4430d773ef8433aae82e08cb02ade4a6ad806a18b1610a48a1728fbdfd5` |

The approved versions were retained. The first compile identified unsupported charset API calls. Connector/NET uses the Oracle-specific charset and collation APIs. Design-time EF also rejected a direct string mapping for `CHAR(36)`. The application now uses an EF value converter to the provider's Guid mapping. The generated initial migration explicitly adds ASCII collation to the UUID columns because the provider retained annotations in the EF snapshot but omitted the column details in scaffolding. This preserves the approved storage and wire representations. [Oracle Connector/NET charset guidance](https://dev.mysql.com/doc/connector-net/en/connector-net-efcore-charset.html)

The registries publish ARM64 manifests, but ARM64 was not run. Windows native ICU interop and the exact host SDK were also outside execution coverage.
