using RadarCiudadano.Core.Domain.Common;

namespace RadarCiudadano.Core.Application.ViewModels.User
{
    public class UserIndexViewModel
    {
        public required PageResult<UserViewModel> Users { get; set; }
        public required UserFilterViewModel Filter { get; set; }
    }
}
