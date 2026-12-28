using Foundry.Domain.SharedKernel;

namespace Foundry.Application.Catalogue;

/// <summary>A guide as its reader opens it: the team that wrote it, its title, when it last changed and its Markdown as written, never verified.</summary>
public sealed record ApiGuideViewModel(ApiOwner Owner, GuideOutlineViewModel Guide, string Text);
