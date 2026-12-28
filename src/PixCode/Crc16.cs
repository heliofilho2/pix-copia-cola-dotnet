namespace PixCode;

/// <summary>CRC-16/CCITT-FALSE (polynomial 0x1021, start 0xFFFF), as the EMV standard asks.</summary>
public static class Crc16
{
    public static string Compute(string text)
    {
        ushort crc = 0xFFFF;
        foreach (var b in System.Text.Encoding.UTF8.GetBytes(text))
        {
            crc ^= (ushort)(b << 8);
            for (var bit = 0; bit < 8; bit++)
                crc = (ushort)((crc & 0x8000) != 0 ? (crc << 1) ^ 0x1021 : crc << 1);
        }
        return crc.ToString("X4");
    }
}
