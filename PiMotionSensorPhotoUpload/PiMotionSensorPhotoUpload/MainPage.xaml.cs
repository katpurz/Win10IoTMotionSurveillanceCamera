using System;
using Windows.Devices.Gpio;
using Windows.UI.Xaml;
using Windows.UI.Xaml.Controls;
using Windows.Storage;
using Windows.UI.Xaml.Media.Imaging;

//Azure
using Microsoft.WindowsAzure.Storage;
using Microsoft.WindowsAzure.Storage.Auth;
using Microsoft.WindowsAzure.Storage.Blob;

//Camera
using Windows.Media.Capture;
using Windows.Media.MediaProperties;
using Windows.Storage.Streams;
using System.Threading.Tasks;
using Windows.UI.Core;

namespace PiMotionSensorPhotoUpload
{
    public sealed partial class MainPage : Page
    {
        // Azure Account Values
        // TODO: Substitute your actual values below and use secure methods for production
        //private readonly string Azure_StorageAccountName = Environment.GetEnvironmentVariable("AZURE_STORAGE_ACCOUNT_NAME");
        private readonly string Azure_StorageAccountName = "iitsstorage2";
        //private readonly string Azure_ContainerName = Environment.GetEnvironmentVariable("AZURE_CONTAINER_NAME");
        private readonly string Azure_ContainerName = "pimotionpics";
        //private readonly string Azure_AccessKey = Environment.GetEnvironmentVariable("AZURE_ACCESS_KEY");
        private readonly string Azure_AccessKey = "6vh19uDYU117B7DNaYJMVxlcrMnNWEhpfgf6x5t4wcnlzURxzdZanO8i4jwd0gsLFvQJkvT5bpQEcTiPzYLglA==";

        // Status LED variables
        private const int LED_PIN = 5;
        private GpioPin PinLED;

        // PIR Motion Detector variables

        // TODO: OM changed code to use a  raspberry pi, will use same pin number as the security system app!
        // private const int PIR_PIN = 16; This is the original code
        private const int PIR_PIN = 4;
        private GpioPin PinPIR;

        // Web cam variables
        private MediaCapture MediaCap;
        private bool IsInPictureCaptureMode = false;

        /// <summary>
        /// Entry point of the application
        /// </summary>
        public MainPage()
        {
            InitializeComponent();
            InitializeWebcam();
            InitializeGPIO();
            LightLED(true); // Turn the Status LED on
        }

        #region GPIO code (LED & PIR)

        /// <summary>
        /// Initialize the GPIO ports on the Raspberry Pi
        /// OM_MOD: On the Raspberry Pi 2B the pin # is 4. GPIO PIN 16 = PIR Signal 
        /// GPIO PIN  5 = LED Status
        /// </summary>
        private void InitializeGPIO()
        {
            try
            {
                var gpio = GpioController.GetDefault();

                if (gpio == null)
                {
                    PinLED = null;
                    GpioStatus.Text = "No GPIO controller found on this device.";
                    return;
                }

                PinLED = gpio.OpenPin(LED_PIN);
                PinLED.SetDriveMode(GpioPinDriveMode.Output);

                PinPIR = gpio.OpenPin(PIR_PIN);
                PinPIR.DebounceTimeout = TimeSpan.FromMilliseconds(50);
                PinPIR.SetDriveMode(GpioPinDriveMode.Input);
                PinPIR.ValueChanged += PinPIR_ValueChanged;

                GpioStatus.Text = $"GPIO pins {LED_PIN} & {PIR_PIN} initialized correctly.";
            }
            catch (Exception ex)
            {
                GpioStatus.Text = $"GPIO init error: {ex.Message}";
            }
        }

        /// <summary>
        /// Event called when PinPIR (GPIO PIN 4) changes (PIR signal)
        /// </summary>
        private async void PinPIR_ValueChanged(GpioPin sender, GpioPinValueChangedEventArgs args)
        {
            if (IsInPictureCaptureMode)
                return;

            IsInPictureCaptureMode = true;
            LightLED(false); // Turn off the LED

            try
            {
                await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, async () =>
                {
                    PIRStatus.Text = $"New PIR pin value: {args.Edge}";

                    // TODO: OM- Trying to mod the code so as to only take a picture either on the rising edge or the falling edge but not both!
                    if (args.Edge == GpioPinEdge.RisingEdge)
                    {
                        StorageFile picture = await TakePicture();
                        if (picture != null)
                            await UploadPictureToAzure(picture);
                    }
                }).AsTask(); // Convert IAsyncAction to Task
            }
            catch (Exception ex)
            {
                await Dispatcher.RunAsync(CoreDispatcherPriority.Normal, () =>
                {
                    PIRStatus.Text = $"PIR Error: {ex.Message}";
                }).AsTask(); // Convert IAsyncAction to Task
            }
            finally
            {
                IsInPictureCaptureMode = false;
                LightLED(true); // Turn the LED Status Light on
            }
        }

        /// <summary>
        /// Toggles LOW/HIGH values to LED's GPIO port to turn LED either on or off
        /// </summary>
        private void LightLED(bool show = true)
        {
            if (PinLED == null)
                return;

            PinLED.Write(show ? GpioPinValue.Low : GpioPinValue.High);
        }

        #endregion

        #region Web cam code

        /// <summary>
        /// Initializes the USB Web cam
        /// </summary>
        private async void InitializeWebcam(object sender = null, RoutedEventArgs e = null)
        {
            try
            {
                MediaCap = new MediaCapture();
                await MediaCap.InitializeAsync();
                MediaCap.Failed += MediaCapture_Failed;
                AppStatus.Text = "Camera initialized...Waiting for MOTION";
            }
            catch (Exception ex)
            {
                AppStatus.Text = $"Unable to initialize camera: {ex.Message}";
            }
        }

        /// <summary>
        /// Takes a picture from the web cam
        /// </summary>
        public async Task<StorageFile> TakePicture()
        {
            try
            {
                CaptureImage.Source = null;
                StorageFile photoFile = await KnownFolders.PicturesLibrary.CreateFileAsync(
                    "RaspPiSecurityPic.jpg", CreationCollisionOption.GenerateUniqueName);

                ImageEncodingProperties imageProperties = ImageEncodingProperties.CreateJpeg();
                await MediaCap.CapturePhotoToStorageFileAsync(imageProperties, photoFile);

                using (IRandomAccessStream photoStream = await photoFile.OpenReadAsync())
                {
                    BitmapImage bitmap = new BitmapImage();
                    bitmap.SetSource(photoStream);
                    CaptureImage.Source = bitmap;
                }

                AppStatus.Text = $"Took Photo: {photoFile.Name}";
                return photoFile;
            }
            catch (Exception ex)
            {
                AppStatus.Text = $"Error taking picture: {ex.Message}";
                return null;
            }
        }

        /// <summary>
        /// Callback function for any failures in MediaCapture operations
        /// </summary>
        private void MediaCapture_Failed(MediaCapture currentCaptureObject, MediaCaptureFailedEventArgs currentFailure)
        {
            AppStatus.Text = currentFailure.Message;
        }

        #endregion

        #region Azure Code

        /// <summary>
        /// Upload the StorageFile to Azure Blob Storage
        /// </summary>
        private async Task UploadPictureToAzure(StorageFile file)
        {
            try
            {
                StorageCredentials creds = new StorageCredentials(Azure_StorageAccountName, Azure_AccessKey);
                CloudStorageAccount account = new CloudStorageAccount(creds, useHttps: true);
                CloudBlobClient client = account.CreateCloudBlobClient();
                CloudBlobContainer sampleContainer = client.GetContainerReference(Azure_ContainerName);
                CloudBlockBlob blob = sampleContainer.GetBlockBlobReference(file.Name);

                await blob.UploadFromFileAsync(file);
            }
            catch (Exception ex)
            {
                AppStatus.Text = ex.ToString();
            }
        }

        #endregion
    }
}
