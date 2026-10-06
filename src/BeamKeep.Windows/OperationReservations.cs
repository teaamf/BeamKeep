namespace BeamKeep.Windows;

// Keep these receipts across note edits and settings changes. They deliberately do
// not claim delivery: a reserved operation may have stopped before, during or after
// its append. Deleting receipts removes replay protection for those operation IDs.
internal static class OperationReservations
{
    public static bool TryReserve(string dataDirectory, Guid operationId)
    {
        using var dataGuard = SafeVault.GuardDirectory(dataDirectory);
        string directory = Path.Combine(dataDirectory, "append-operations");
        Directory.CreateDirectory(directory);
        using var operationGuard = SafeVault.GuardDirectory(directory);
        string file = Path.Combine(directory, $"{operationId:N}.reserved");
        FileStream receipt;
        try { receipt = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None); }
        catch (IOException ex) when ((ex.HResult & 0xffff) is 80 or 183) { return false; }
        using (receipt)
        {
            receipt.Write("beamkeep-append-reservation-v1\n"u8);
            receipt.Flush(true);
        }
        return true;
    }
}
