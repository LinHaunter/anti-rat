using System;
using System.Windows.Media.Imaging;
using System.Windows.Threading;

namespace Antirat;

public class Cats : System.Windows.Controls.Image
{
    public Cats()
    {
        var frames = new BitmapImage[6];
        for (var i = 0; i < frames.Length; i++)
            frames[i] = new BitmapImage(new Uri($"pack://application:,,,/Assets/cat{i}.png"));
        Source = frames[0];
        var step = 0;
        var timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        timer.Tick += (_, _) => Source = frames[++step % frames.Length];
        timer.Start();
    }
}
