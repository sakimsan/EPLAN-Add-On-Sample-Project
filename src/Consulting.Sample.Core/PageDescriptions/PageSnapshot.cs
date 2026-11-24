namespace Consulting.Sample.Core.PageDescriptions;

/// <summary>
/// What the planner needs to know about one page, read from EPLAN by the add-in. It holds plain values only, so the
/// planner and its tests never touch the EPLAN API.
/// </summary>
/// <param name="Id">EPLAN's string identifier of the page, stable while the page exists.</param>
/// <param name="FullName">Full page name as the page navigator shows it, e.g. <c>=A1+S1/12</c>.</param>
/// <param name="StoredDescription">The page description in EPLAN's storage form (<c>de_DE@Text;en_US@Text;</c>).</param>
/// <param name="WriteProtected">Whether the page is write-protected and must not be changed.</param>
public sealed record PageSnapshot(string Id, string FullName, string StoredDescription, bool WriteProtected);
