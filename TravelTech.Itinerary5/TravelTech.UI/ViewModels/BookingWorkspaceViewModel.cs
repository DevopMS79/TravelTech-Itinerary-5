using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TravelTech.Shared.Models;

namespace TravelTech.UI.ViewModels;

public class BookingWorkspaceViewModel
{
    public BookingModel? Booking { get; set; }

    public bool HasBooking => Booking != null;
}