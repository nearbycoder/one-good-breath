using System;

namespace OGB
{
    /// <summary>The only place that knows which class stands behind which interface. Order = order of Init, On and Frame.</summary>
    public static class Modules
    {
        public static readonly (string Name, Func<IModule> Make, Action<IModule> Put)[] All =
        {
            ("Gfx", () => new Gfx(), m => G.Gfx = (IGfx)m),
            ("Stage", () => new Stage(), m => G.Stage = (IStage)m),
            ("Glass", () => new Glass(), m => G.Glass = (IGlass)m),
            ("Fx", () => new Fx(), m => G.Fx = (IFx)m),
            ("Sound", () => new Sound(), m => G.Sound = (ISound)m),
            ("Ui", () => new Ui(), m => G.Ui = (IUi)m),
        };
    }
}
