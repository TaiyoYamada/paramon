#import <UIKit/UIKit.h>
#import "UI/UnityAppController+ViewHandling.h"

static UIImageView *launchImage;

@interface ParamonLaunchController : UnityAppController
@end

IMPL_APP_CONTROLLER_SUBCLASS(ParamonLaunchController)

@implementation ParamonLaunchController
- (void)willStartWithViewController:(UIViewController *)controller
{
    [super willStartWithViewController:controller];
    // iPadOSが起動画面を閉じてからUnityが描き始めるまで同じ格納庫を保つ。
    launchImage = [[UIImageView alloc] initWithImage:[UIImage imageNamed:@"ParamonBay"]];
    launchImage.contentMode = UIViewContentModeCenter;
    launchImage.clipsToBounds = YES;
    launchImage.frame = controller.view.bounds;
    launchImage.autoresizingMask = UIViewAutoresizingFlexibleWidth | UIViewAutoresizingFlexibleHeight;
    [controller.view addSubview:launchImage];
}
@end

extern "C" void ParamonFirstFrame()
{
    dispatch_async(dispatch_get_main_queue(), ^{
        [UIView animateWithDuration:0.12
            animations:^{
                launchImage.alpha = 0;
            }
            completion:^(BOOL finished) {
                [launchImage removeFromSuperview];
                launchImage = nil;
            }];
    });
}
