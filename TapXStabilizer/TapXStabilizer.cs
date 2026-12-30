using System;
using System.Diagnostics;
using System.Numerics;
using OpenTabletDriver.Plugin.Attributes;
using OpenTabletDriver.Plugin.Output;
using OpenTabletDriver.Plugin.Tablet;

namespace TapXStabilizer
{
    [PluginName("TapX Stabilizer")]
    public class TapXStabilizerFilter : IPositionedPipelineElement<IDeviceReport>
    {
        private enum Phase { Free, Held, Blending }

        // A gap this long means the pen left range, so old state is stale.
        private const double StaleMs = 100;

        private Phase phase;
        private bool wasDown, hasLast;
        private Vector2 anchor, lastOutput, offset;
        private double phaseStart, holdFor, lastTime;

        internal Func<double> Now = () => Stopwatch.GetTimestamp() * 1000.0 / Stopwatch.Frequency;

        public event Action<IDeviceReport>? Emit;

        public PipelinePosition Position => PipelinePosition.PreTransform;

        [TabletReference]
        public TabletReference? Tablet { get; set; }

        [SliderProperty("Tap hold time", 0f, 100f, 25f), DefaultPropertyValue(25f), Unit("ms")]
        [ToolTip("Longest time the cursor stays frozen after the pen touches down.")]
        public float TapHoldMs { get; set; } = 25f;

        [SliderProperty("Lift hold time", 0f, 100f, 15f), DefaultPropertyValue(15f), Unit("ms")]
        [ToolTip("Longest time the cursor stays frozen after the pen lifts.")]
        public float LiftHoldMs { get; set; } = 15f;

        [SliderProperty("Release distance", 0.1f, 5f, 1f), DefaultPropertyValue(1f), Unit("mm")]
        [ToolTip("Moving farther than this ends the freeze early, so real aim movement gets through.")]
        public float ReleaseMm { get; set; } = 1f;

        [SliderProperty("Blend time", 0f, 50f, 10f), DefaultPropertyValue(10f), Unit("ms")]
        [ToolTip("Time taken to glide back to the pen position after a freeze.")]
        public float BlendMs { get; set; } = 10f;

        [SliderProperty("Contact threshold", 0f, 20f, 0f), DefaultPropertyValue(0f), Unit("%")]
        [ToolTip("Pressure above this counts as touching. Keep it at or below your tip activation threshold.")]
        public float ContactPercent { get; set; }

        public void Consume(IDeviceReport? report)
        {
            if (report is ITabletReport pen)
                Process(pen);
            else if (report is OutOfRangeReport)
                Reset();

            Emit?.Invoke(report!);
        }

        private void Reset()
        {
            phase = Phase.Free;
            wasDown = hasLast = false;
        }

        private void Process(ITabletReport pen)
        {
            var specs = Tablet?.Properties?.Specifications;
            if (specs?.Digitizer == null || specs.Pen == null)
                return;

            double now = Now();
            if (hasLast && now - lastTime > StaleMs)
                Reset();
            lastTime = now;

            var digitizer = specs.Digitizer;
            var mmPerUnit = new Vector2(digitizer.Width / digitizer.MaxX, digitizer.Height / digitizer.MaxY);
            var input = pen.Position;
            bool down = pen.Pressure > specs.Pen.MaxPressure * ContactPercent / 100f;

            if (down != wasDown)
            {
                // Freeze where the cursor was just before the contact changed.
                anchor = hasLast ? lastOutput : input;
                holdFor = down ? TapHoldMs : LiftHoldMs;
                phaseStart = now;
                phase = Phase.Held;
                wasDown = down;
            }

            var output = input;

            if (phase == Phase.Held)
            {
                bool expired = now - phaseStart >= holdFor;
                bool moved = ((input - anchor) * mmPerUnit).Length() > ReleaseMm;
                if (expired || moved)
                {
                    offset = anchor - input;
                    phaseStart = now;
                    phase = Phase.Blending;
                }
                else
                {
                    output = anchor;
                }
            }

            if (phase == Phase.Blending)
            {
                double t = BlendMs <= 0 ? 1 : (now - phaseStart) / BlendMs;
                if (t >= 1)
                    phase = Phase.Free;
                else
                    output = input + offset * (float)(1 - t);
            }

            pen.Position = output;
            lastOutput = output;
            hasLast = true;
        }
    }
}
