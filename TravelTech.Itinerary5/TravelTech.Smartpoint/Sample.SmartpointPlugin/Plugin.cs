namespace TravelTech.Smartpoint
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.Linq;
    using System.Text.RegularExpressions;
    using System.Windows;
    using System.Windows.Controls;
    using System.Windows.Documents;

    using Sample.SmartpointPlugin.Controls;
    using Sample.SmartpointPlugin.ViewModels;

    using Travelport.Smartpoint.Common;
    using Travelport.Smartpoint.Controls;
    using Travelport.Smartpoint.Controls.Pnr;
    using Travelport.Smartpoint.Helpers.Core;
    using Travelport.Smartpoint.Helpers.PNR;
    using Travelport.Smartpoint.Helpers.UI;
    using Travelport.TravelData;
    using TravelTech.Smartpoint.Services;

    public class Plugin : HostPlugin
    {
        private readonly BookingService _bookingService = new BookingService();

        #region Public Methods and Operators

        public override void Execute()
        {
            CoreHelper.Instance.OnSmartpointReady += this.OnSmartpointReadyHandler;
        }

        #endregion

        #region Methods

        /// <summary>
        /// Sets the weather popup control in the UI. It will show only when there are air segments in the BF.
        /// </summary>
        /// <param name="bf">The bf.</param>
        /// <param name="pnrViewer">The PNR viewer.</param>
        private void SetWeatherPopup(BookingFile bf, PnrViewerControl pnrViewer)
        {
            // only if there is a BF and there are air segments.
            if (bf != null && bf.AirSegments.Any())
            {
                // add our button
                if (!pnrViewer.PnrContextualToolbar.Any(p => p is ToolbarButton))
                {
                    var toolbarButton = new ToolbarButton();
                    var weatherControl = new WeatherControl();
                    var vm = new WeatherVM();
                    weatherControl.DataContext = vm;
                    toolbarButton.DataContext = vm;
                    pnrViewer.PnrContextualToolbar.Add(toolbarButton);
                }
            }
            else
            {
                // remove our button
                if (pnrViewer.PnrContextualToolbar.Any(p => p is ToolbarButton))
                {
                    SmartPnrContextualToolbarButton buttonToRemove =
                        pnrViewer.PnrContextualToolbar.FirstOrDefault(p => p is ToolbarButton);
                    pnrViewer.PnrContextualToolbar.Remove(buttonToRemove);
                }
            }
        }

        private void AddTT5CustomToolbarButton()
        {
            var window = UIHelper.Instance.CurrentSmartTerminalWindow;

            if (window == null || window.CustomToolbar == null)
                return;

            if (window.CustomToolbar.Any(b => b is RefreshTT5CustomButton))
                return;

            var refreshButton = new RefreshTT5CustomButton();
            window.CustomToolbar.Add(refreshButton);
        }

        /// <summary>
        /// Adds a manual "TT5" refresh button to the PNR toolbar. Unlike the
        /// old OnBookingFileDisplayed hook, this only exports when the agent
        /// explicitly clicks it - that event fired on nearly every PNR action
        /// (sell, remark, redisplay, etc.), which was making normal Smartpoint
        /// work slower than it needed to be.
        /// </summary>
        //private void SetTT5RefreshButton(BookingFile bf, PnrViewerControl pnrViewer)
        //{
        //    if (bf != null && bf.AirSegments.Any())
        //    {
        //        if (!pnrViewer.PnrContextualToolbar.Any(p => p is RefreshTT5Button))
        //        {
        //            var refreshButton = new RefreshTT5Button();
        //            pnrViewer.PnrContextualToolbar.Add(refreshButton);
        //        }
        //    }
        //    else
        //    {
        //        if (pnrViewer.PnrContextualToolbar.Any(p => p is RefreshTT5Button))
        //        {
        //            var buttonToRemove =
        //                pnrViewer.PnrContextualToolbar.FirstOrDefault(p => p is RefreshTT5Button);
        //            pnrViewer.PnrContextualToolbar.Remove(buttonToRemove);
        //        }
        //    }
        //}

        /// <summary>
        /// Called when OnBookingFileDisplayedHandler happens.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="BookingFileDisplayedEventArgs"/> instance containing the event data.</param>
        private void OnBookingFileDisplayedHandler(object sender, BookingFileDisplayedEventArgs e)
        {
            // TT5 export no longer runs automatically here - see
            // SetTT5RefreshButton. This handler now only manages the weather
            // popup and keeps the TT5 button visible/hidden in step with
            // whether a PNR with air segments is on screen.
            var pnrViewer = sender as PnrViewerControl;
            SetWeatherPopup(e.BookingFile, pnrViewer);
            //SetTT5RefreshButton(e.BookingFile, pnrViewer);
        }

        /// <summary>
        /// Called when OnSmartpointReadyHandler happens.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="CoreHelperEventArgs"/> instance containing the event data.</param>
        private void OnSmartpointReadyHandler(object sender, CoreHelperEventArgs e)
        {
            // Merge resource dictionary for styles
            var myStyles = new ResourceDictionary();
            myStyles.Source = new Uri("pack://application:,,,/Sample.SmartpointPlugin;component/Styles/Styles.xaml");
            Application.Current.Resources.MergedDictionaries.Add(myStyles);

            // events
            //CoreHelper.Instance.TerminalCommunication.OnTerminalPreSend += this.OnTerminalPreSendHandler;
            PnrHelper.Instance.OnBookingFileDisplayed += this.OnBookingFileDisplayedHandler;

            // update the status of the weather pop-up
            PnrViewerControl pnrViewer = UIHelper.Instance.CurrentPnrViewerControl;
            this.SetWeatherPopup(pnrViewer.BookingFile, pnrViewer);

            // TT5 button on the always-visible custom toolbar, added once
            this.AddTT5CustomToolbarButton();
        }

        /// <summary>
        /// Called when OnTerminalPreSendHandler happens.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="TerminalEventArgs"/> instance containing the event data.</param>
        /// 
        //private void OnTerminalPreSendHandler(object sender, TerminalEventArgs e)
        //{
            // here we set the regular expression that will match our terminal command.
            //Match match = Regex.Match(e.TerminalEntry, @"^#WEATHER\s(?<city>.*)", RegexOptions.IgnoreCase);
            //if (match.Success)
            //{
                // get the city name
                //var city = match.Groups["city"].Value;
                //if (!string.IsNullOrEmpty(city))
                //{
                    //var weatherControl = new WeatherControl();
                    //var vm = new WeatherVM();
                    //weatherControl.DataContext = vm;
                    //var response = vm.CallService(city);
                    //var listResponse = new List<string>();
                    //listResponse.Add(response);

                    //weatherControl.PopulateWithData(listResponse);
                    //var inline = new InlineUIContainer();
                    //inline.Child =  weatherControl;
                    //UIHelper.Instance.AddTerminalUIContent(e.TEControl, inline);
                    //UIHelper.Instance.AddMessageInTerminal(string.Empty, e.TEControl, true);
                    //UIHelper.Instance.GoToLastSOM(e.TEControl);

                    // optionally I could decide not to continue with the event chain!, but will not do it!
                    //e.Handled = false;
                //}

                // prevents this to be sent to the host!
                //e.TerminalEntry = "";

            //}
        //}

        #endregion
    }
}