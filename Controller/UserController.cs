using AutoMapper;
using Challenges.Data;
using Challenges.DTOs;
using Challenges.Models;
using Challenges.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using System.Linq.Expressions;

namespace Challenges.Controller
{
    [Route("[action]/[controller]"), ApiController]
    public class UserController : ControllerBase
    {
        private readonly SampleDBContext _context;
        private readonly IMapper _mapper;
        private readonly IGenericServices<User> _genericServices;

        public UserController(IGenericServices<User> genericServices, SampleDBContext context, IMapper mapper)
        {
            _context = context;
            _mapper = mapper;
            _genericServices = genericServices;
        }

        [HttpGet]
        public async Task<ActionResult<UserDTO>> Get(int UserId)
        {
            try
            {
                var user = await _context.Users
                    .Where(u => u.UserId == UserId)
                    .Select(u => new UserDTO
                    {
                        UserId = u.UserId,
                        Email = u.Email,
                        FullName = u.FullName,
                        Age = u.Age,
                        Role = u.Role
                    })
                    .FirstOrDefaultAsync();

                if (user == null)
                    return NotFound(new { message = "User not found." });

                return Ok(user);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving the user.", details = ex.Message });
            }
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<UserDTO>>> Gets()
        {
            try
            {
                var entityList = await _genericServices.GetListAsync();
                if (entityList == null || !entityList.Any())
                    return NoContent();

                var dtoList = new List<UserDTO>();
                _mapper.Map(entityList, dtoList);
                return Ok(dtoList);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while retrieving users.", details = ex.Message });
            }
        }

        [HttpPost]
        public async Task<ActionResult<CreateUserDTO>> Post([FromBody] CreateUserDTO model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                if (await _genericServices.EmailExistsAsync(model.Email))
                    return BadRequest(new { message = "Email already exists." });

                // Map data and create user
                var newModel = new User
                {
                    CreatedAt = DateTime.UtcNow
                };
                _mapper.Map(model, newModel);

                var createdUser = await _genericServices.CreateAsync(newModel);
                if (createdUser == null)
                    return StatusCode(500, new { message = "An error occurred while creating the user." });

                return Ok(model);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while creating the user.", details = ex.Message });
            }
        }

        [HttpDelete("{UserId}")]
        [Authorize("RequireAdminRole")]
        public async Task<ActionResult> Delete(int UserId)
        {
            try
            {

                var entity = await _genericServices.GetAsync(UserId);
                if (entity == null)
                    return NotFound(new { message = "User not found." });

                var result = _genericServices.Delete(entity);
                if (result <= 0)
                    return StatusCode(500, new { message = "An error occurred while deleting the user." });

                return Ok(new { message = "User deleted successfully." });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while deleting the user.", details = ex.Message });
            }
        }

        [HttpPut]
        public async Task<ActionResult<UserDTO>> Put([FromBody] UserDTO model)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            try
            {
                if (await _genericServices.EmailExistsAsync(model.Email))
                    return BadRequest(new { message = "Email already exists." });
                var entity = await _genericServices.GetAsync(model.UserId);
                if (entity == null)
                    return NotFound(new { message = "User not found." });

                _mapper.Map(model, entity);
                var updatedUser = await _genericServices.UpdateAsync(entity);
                if (updatedUser == null)
                    return StatusCode(500, new { message = "An error occurred while updating the user." });

                return Ok(model);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An error occurred while updating the user.", details = ex.Message });
            }
        }
    }
}
