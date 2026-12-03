using BeamKeep.Core;

namespace BeamKeep.Windows;

// Keep these receipts across note edits and settings changes. They deliberately do
// not claim delivery: a reserved operation may have stopped before, during or after
// its append. Deleting receipts removes replay protection for those operation IDs.
internal static class OperationReservations
{
    public static bool TryReserve(string dataDirectory, Guid operationId)
    {
        string directory = SafeVault.EnsureSubdirectory(dataDirectory, "append-operations");
        using var operationGuard = SafeVault.GuardDirectory(directory);
        string file = Path.Combine(directory, $"{operationId:N}.reserved");
        FileStream receipt;
        try { receipt = SafeVault.OpenDataFile(file, create: true, write: true); }
        catch (BeamKeepException ex) when (ex.Code == ErrorCodes.OperationAlreadyExists) { return false; }
        using (receipt)
        {
            receipt.Write("beamkeep-append-reservation-v1\n"u8);
            receipt.Flush(true);
        }
        return true;
    }
}
