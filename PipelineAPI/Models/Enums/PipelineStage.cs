namespace PipelineAPI.Models.Enums;

/// <summary>
/// The stages a contact moves through in the sales pipeline.
/// Stored as a string in the database (see AppDbContext) so the data is
/// human-readable, but constrained to this fixed set at compile time.
/// </summary>
public enum PipelineStage
{
    Lead = 0,
    Qualified = 1,
    Proposal = 2,
    Won = 3,
    Lost = 4
}
