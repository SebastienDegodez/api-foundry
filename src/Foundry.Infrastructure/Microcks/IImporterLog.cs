namespace Foundry.Infrastructure.Microcks;

/// <summary>Where the reader of Microcks says that an importer gives an API no owner Foundry can tell; never an importer's URL.</summary>
internal interface IImporterLog
{
    void Warn(string message);
}
