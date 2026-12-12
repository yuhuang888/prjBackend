using System.ComponentModel.DataAnnotations;

namespace prjBackend.Dtos.UserDto
{
    public class UserFvDto
    {

        [Range(1, int.MaxValue)]
        public int CarId { get; set; }
    }
}
