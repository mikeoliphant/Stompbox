using UILayout;

namespace Stompbox
{
    /// <summary>
    /// An image (a label, the logo) over its black shadow, the image of the same name + "Shadow" (StompboxImages makes
    /// them). The shadow is larger than the image all around; a negative margin keeps it out of the layout, so the
    /// element takes the image's size.
    /// </summary>
    public class ShadowedImage : Dock
    {
        ImageElement image;

        public ShadowedImage(string imageName)
        {
            HorizontalAlignment = EHorizontalAlignment.Left;
            VerticalAlignment = EVerticalAlignment.Top;

            image = new ImageElement(imageName)
            {
                HorizontalAlignment = EHorizontalAlignment.Center,
                VerticalAlignment = EVerticalAlignment.Center
            };

            UIImage shadowImage = Layout.Current.GetImage(imageName + "Shadow");

            if (shadowImage != null)
            {
                float marginX = (shadowImage.LogicalWidth - image.Image.LogicalWidth) / 2;
                float marginY = (shadowImage.LogicalHeight - image.Image.LogicalHeight) / 2;

                Children.Add(new ImageElement(shadowImage)
                {
                    HorizontalAlignment = EHorizontalAlignment.Center,
                    VerticalAlignment = EVerticalAlignment.Center,
                    Margin = new LayoutPadding(-marginX, -marginY)
                });
            }

            Children.Add(image);
        }

        /// <summary>The image's tint (the shadow stays black).</summary>
        public UIColor Color
        {
            get { return image.Color; }
            set { image.Color = value; }
        }
    }
}
