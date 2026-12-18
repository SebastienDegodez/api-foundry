using Foundry.Application.Proposal;

namespace Foundry.Infrastructure.Forges;

/// <summary>The pull requests of one forge Foundry opens, then rewrites (E1.5, FR-302).</summary>
internal interface IForgePullRequests : IPullRequestForgeGateway, IForgePullRequestUpdates;
