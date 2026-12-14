#nullable disable
using System.Globalization;
using System.Text;

namespace BetterAmongUs.Farm;

internal static class Json
{
	internal static string Num(float value)
	{
		return value.ToString("0.##", CultureInfo.InvariantCulture);
	}

	internal static void Str(StringBuilder sb, string value)
	{
		sb.Append('"');
		if (value != null)
		{
			foreach (char c in value)
			{
				switch (c)
				{
				case '"':
					sb.Append("\\\"");
					continue;
				case '\\':
					sb.Append("\\\\");
					continue;
				case '\n':
					sb.Append("\\n");
					continue;
				case '\r':
					sb.Append("\\r");
					continue;
				case '\t':
					sb.Append("\\t");
					continue;
				}
				if (c < ' ')
				{
					StringBuilder stringBuilder = sb.Append("\\u");
					int num = c;
					stringBuilder.Append(num.ToString("x4", CultureInfo.InvariantCulture));
				}
				else
				{
					sb.Append(c);
				}
			}
		}
		sb.Append('"');
	}
}
