#import <Foundation/Foundation.h>
#import <UIKit/UIKit.h>

static UIImpactFeedbackGenerator *sLightImpactGenerator = nil;
static UIImpactFeedbackGenerator *sMediumImpactGenerator = nil;
static UIImpactFeedbackGenerator *sHeavyImpactGenerator = nil;

static UIImpactFeedbackGenerator *GetImpactGenerator(int amplitude)
{
    if (amplitude >= 180)
    {
        if (sHeavyImpactGenerator == nil)
        {
            sHeavyImpactGenerator = [[UIImpactFeedbackGenerator alloc]
                initWithStyle:UIImpactFeedbackStyleHeavy];
        }
        return sHeavyImpactGenerator;
    }

    if (amplitude >= 80)
    {
        if (sMediumImpactGenerator == nil)
        {
            sMediumImpactGenerator = [[UIImpactFeedbackGenerator alloc]
                initWithStyle:UIImpactFeedbackStyleMedium];
        }
        return sMediumImpactGenerator;
    }

    if (sLightImpactGenerator == nil)
    {
        sLightImpactGenerator = [[UIImpactFeedbackGenerator alloc]
            initWithStyle:UIImpactFeedbackStyleLight];
    }
    return sLightImpactGenerator;
}

extern "C"
{
    void NativeVibrate(int duration, int amplitude)
    {
        if (duration <= 0 || amplitude <= 0)
        {
            return;
        }

        int clampedAmplitude = MIN(MAX(amplitude, 1), 255);
        dispatch_async(dispatch_get_main_queue(), ^{
            UIImpactFeedbackGenerator *generator =
                GetImpactGenerator(clampedAmplitude);
            CGFloat intensity =
                MIN(MAX(clampedAmplitude / 255.0, 0.1), 1.0);

            [generator prepare];
            [generator impactOccurredWithIntensity:intensity];
        });
    }
}
