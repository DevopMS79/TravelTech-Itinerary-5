namespace TravelTech.Smartpoint
{
    using System.Linq;

    using Sample.SmartpointPlugin.Controls;

    using Travelport.Smartpoint.Common;
    using Travelport.Smartpoint.Helpers.Core;
    using Travelport.Smartpoint.Helpers.UI;

    public class Plugin : HostPlugin
    {
        #region Public Methods and Operators

        public override void Execute()
        {
            CoreHelper.Instance.OnSmartpointReady += this.OnSmartpointReadyHandler;
        }

        #endregion

        #region Methods

        /// <summary>
        /// Adds the "TT5" button to the always-visible custom toolbar.
        /// Registered once here (not per-PNR) since CustomToolbar persists
        /// regardless of whether a PNR is displayed.
        /// </summary>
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
        /// Called when OnSmartpointReadyHandler happens.
        /// </summary>
        /// <param name="sender">The sender.</param>
        /// <param name="e">The <see cref="CoreHelperEventArgs"/> instance containing the event data.</param>
        private void OnSmartpointReadyHandler(object sender, CoreHelperEventArgs e)
        {
            // TT5 button on the always-visible custom toolbar, added once
            // when Smartpoint finishes loading.
            this.AddTT5CustomToolbarButton();
        }

        #endregion
    }
}