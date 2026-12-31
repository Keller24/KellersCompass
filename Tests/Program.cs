using System;
using KellersCompass;

int failed = 0, run = 0;
void Check(bool ok, string what) { run++; if (!ok) { failed++; Console.WriteLine("FAIL " + what); } }
bool Near(float a, float b) { float d = Math.Abs(a - b) % 360f; return Math.Min(d, 360f - d) < 0.01f; }

// Unity: +Z is forward, +X is right. With north at +Z, right must read as east.
Check(Near(Heading.Between(0, 1, 0, 1), 0), "north");
Check(Near(Heading.Between(0, 1, 1, 0), 90), "east");
Check(Near(Heading.Between(0, 1, 0, -1), 180), "south");
Check(Near(Heading.Between(0, 1, -1, 0), 270), "west");

// Any north, any view: turning right by d must raise the heading by d, whatever the vector lengths.
for (int north = 0; north < 360; north += 7)
    for (int turn = 0; turn < 360; turn += 3)
    {
        double n = north * Math.PI / 180, v = (north + turn) * Math.PI / 180;
        float h = Heading.Between((float)Math.Sin(n), (float)Math.Cos(n), (float)Math.Sin(v) * 0.2f, (float)Math.Cos(v) * 0.2f);
        Check(Near(h, turn) && h >= 0 && h < 360, $"north {north} turn {turn}: {h}");
    }

Check(float.IsNaN(Heading.Between(0, 1, 0, 0)), "straight up has no heading");
Check(float.IsNaN(Heading.Between(0, 0, 0, 1)), "missing north");
Check(Heading.Wrap(-1e-9f) is >= 0 and < 360, "tiny negative wraps below 360");
Check(Heading.Bearing(359.6f) == 0, "359.6 reads 000");
Check(Heading.Bearing(359.4f) == 359, "359.4 reads 359");
Check(Heading.Bearing(0.5f) == 1, "0.5 rounds up");
for (int d = -180; d <= 540; d++) Check(Heading.Label(d) == Heading.Label(d + 360), "label repeats every circle " + d);
Check(Heading.Label(0) == "N" && Heading.Label(90) == "E" && Heading.Label(180) == "S" && Heading.Label(270) == "W", "points");
Check(Heading.Label(-45) == "NW" && Heading.Label(405) == "NE" && Heading.Label(375) == "15", "labels past the ends");
Console.WriteLine($"{run - failed} of {run} checks passed.");
return failed == 0 ? 0 : 1;
