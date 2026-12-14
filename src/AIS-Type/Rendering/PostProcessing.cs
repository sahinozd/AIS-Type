using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace AisType;

// Screen-space polish without custom shaders: a bloom glow built from a chain of
// downsampled render targets, a soft vignette, and a short screen shake.
internal sealed partial class AisGame
{
    // Only light brighter than this per color channel contributes to the glow
    private const float BloomThreshold = 0.5f;
    private static readonly float[] BloomStrength = [0.7f, 0.8f, 0.9f];

    private RenderTarget2D[] bloomChain = [];
    private Texture2D vignette = null!;
    private float shake;
    private Vector2 shakeOffset;

    // result = destination - source: subtracting a constant keeps only the bright parts
    private static readonly BlendState SubtractBlend = new()
    {
        ColorBlendFunction = BlendFunction.ReverseSubtract,
        ColorSourceBlend = Blend.One,
        ColorDestinationBlend = Blend.One,
        AlphaBlendFunction = BlendFunction.Add,
        AlphaSourceBlend = Blend.Zero,
        AlphaDestinationBlend = Blend.One
    };

    private void LoadPostProcessing()
    {
        // Half, quarter, eighth and sixteenth of the logical resolution
        bloomChain = new RenderTarget2D[4];
        for (int i = 0; i < bloomChain.Length; i++)
            bloomChain[i] = new RenderTarget2D(GraphicsDevice,
                Math.Max(1, Simulation.Width >> i), Math.Max(1, Simulation.Height >> i), false, SurfaceFormat.Color, DepthFormat.None);
        vignette = CreateVignette(GraphicsDevice, 256, 144);
    }

    private void UnloadPostProcessing()
    {
        foreach (RenderTarget2D target in bloomChain) target.Dispose();
        vignette.Dispose();
    }

    private static Texture2D CreateVignette(GraphicsDevice device, int width, int height)
    {
        var pixels = new Color[width * height];
        for (int y = 0; y < height; y++)
            for (int x = 0; x < width; x++)
            {
                float dx = (x + 0.5f) / width * 2 - 1, dy = (y + 0.5f) / height * 2 - 1;
                float distance = MathF.Sqrt(dx * dx * 0.85f + dy * dy);
                float t = Math.Clamp((distance - 0.62f) / 0.7f, 0, 1);
                float alpha = t * t * (3 - 2 * t) * 0.5f;
                pixels[y * width + x] = new Color(0, 0, 0, alpha); // premultiplied black
            }
        var texture = new Texture2D(device, width, height);
        texture.SetData(pixels);
        return texture;
    }

    // Transform for the logical 960x540 scene on the 2x canvas, including screen shake
    private Matrix CanvasTransform => Matrix.CreateTranslation(shakeOffset.X, shakeOffset.Y, 0) * Matrix.CreateScale(2f, 2f, 1f);

    private void BeginCanvas(BlendState blend) =>
        batch.Begin(samplerState: SamplerState.LinearClamp, blendState: blend, transformMatrix: CanvasTransform);

    // Darkens the screen edges of the play area; drawn before the HUD so it stays readable
    private void DrawVignette() => batch.Draw(vignette, new Rectangle(0, 0, Simulation.Width, Simulation.Height), Color.White);

    private void AddShake(float amount) => shake = Math.Max(shake, amount);

    private void UpdateShake(float dt)
    {
        shake = Math.Max(0, shake - dt * 18);
        bool inFlight = screen is Screen.Playing or Screen.GameOver;
        shakeOffset = inFlight && shake > 0
            ? new Vector2(MathF.Sin(clock * 91) * shake, MathF.Cos(clock * 77) * shake * 0.8f)
            : Vector2.Zero;
    }

    // Extracts the bright parts of the finished canvas and blurs them down the chain
    private void BuildBloom()
    {
        GraphicsDevice.SetRenderTarget(bloomChain[0]);
        GraphicsDevice.Clear(Color.Black);
        batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp);
        batch.Draw(canvas, bloomChain[0].Bounds, Color.White);
        batch.End();
        batch.Begin(SpriteSortMode.Deferred, SubtractBlend);
        art.Box(0, 0, bloomChain[0].Width, bloomChain[0].Height, new Color(BloomThreshold, BloomThreshold, BloomThreshold, 1f));
        batch.End();
        for (int i = 1; i < bloomChain.Length; i++)
        {
            RenderTarget2D source = bloomChain[i - 1], target = bloomChain[i];
            GraphicsDevice.SetRenderTarget(target);
            GraphicsDevice.Clear(Color.Black);
            // Four bilinear taps offset by half a pixel give a smooth tent filter per level
            batch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp);
            foreach (Vector2 offset in new[] { new Vector2(-0.5f, -0.5f), new Vector2(0.5f, -0.5f), new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f) })
                batch.Draw(source, new Vector2(offset.X, offset.Y), null, Color.White * 0.25f, 0, Vector2.Zero,
                    target.Width / (float)source.Width, SpriteEffects.None, 0);
            batch.End();
        }
    }

    // Draws the finished canvas with its glow onto the current render target
    private void PresentCanvas(Rectangle destination)
    {
        batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, SamplerState.LinearClamp);
        batch.Draw(canvas, destination, Color.White);
        batch.End();
        batch.Begin(SpriteSortMode.Deferred, BlendState.Additive, SamplerState.LinearClamp);
        for (int i = 1; i < bloomChain.Length; i++)
            batch.Draw(bloomChain[i], destination, Color.White * BloomStrength[i - 1]);
        batch.End();
    }
}
