namespace Foundry.Api.Traffic;

/// <summary>
/// The connections the OTLP receiver keeps open (E2.1, §11 Innocuité): at most so many in all, and so many from one remote
/// address, so that no client alone, nor two, keeps the others' Collectors out.
/// </summary>
internal sealed class ConnectionCount(int most, int mostFromOneAddress)
{
    private readonly Lock gate = new();
    private readonly Dictionary<string, int> fromAddress = [];
    private int open;

    /// <summary>Counts a connection from this address, if it fits.</summary>
    public bool Admitted(string address)
    {
        lock (gate)
        {
            var fromIt = fromAddress.GetValueOrDefault(address);
            if (open >= most || fromIt >= mostFromOneAddress)
            {
                return false;
            }

            fromAddress[address] = fromIt + 1;
            open++;
            return true;
        }
    }

    /// <summary>No longer counts a connection from this address.</summary>
    public void Released(string address)
    {
        lock (gate)
        {
            if (fromAddress.TryGetValue(address, out var count))
            {
                if (count == 1)
                {
                    fromAddress.Remove(address);
                }
                else
                {
                    fromAddress[address] = count - 1;
                }
            }

            open--;
        }
    }

    public int Open()
    {
        lock (gate)
        {
            return open;
        }
    }

    public int OpenFrom(string address)
    {
        lock (gate)
        {
            return fromAddress.GetValueOrDefault(address);
        }
    }
}
