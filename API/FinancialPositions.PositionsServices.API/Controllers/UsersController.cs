using FinancialPositions.Core.Events;
using FinancialPositions.Infrastructure.MessageBus.Core;
using FinancialPositions.PositionsServices.API.Models;
using FinancialPositions.PositionsServices.Core.Entities;
using FinancialPositions.PositionsServices.Core.Repositories;
using Microsoft.AspNetCore.Mvc;

namespace FinancialPositions.PositionsServices.API.Controllers
{
    /// <summary>
    /// Manage users
    /// </summary>
    [ApiController]
    [Route("api/[controller]")]
    public class UsersController : ControllerBase
    {
        private readonly IUserRepository userRepository;
        private readonly IMessageBus bus;
        private readonly ILogger<UsersController> logger;

        public UsersController(IUserRepository userRepository, IMessageBus bus, ILogger<UsersController> logger)
        {
            this.userRepository = userRepository;
            this.bus = bus;
            this.logger = logger;
        }

        /// <summary>
        /// Get all users. In a real application this would be protected and paginated, but for demo purposes we can return all users here.
        /// </summary>
        /// <returns></returns>
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var users = await userRepository.GetAllAsync();
            return Ok(users);
        }

        /// <summary>
        /// Retrieves the user with the specified unique identifier.
        /// </summary>
        /// <param name="id">The unique identifier of the user to retrieve.</param>
        /// <returns>An <see cref="IActionResult"/> containing the user data if found; otherwise, a NotFound result.</returns>
        [HttpGet("{id}")]
        public async Task<IActionResult> Get(Guid id)
        {
            var user = await userRepository.GetByIdAsync(id);

            if (user == null)
                return NotFound();

            return Ok(user);
        }

        /// <summary>
        /// Registers a new user
        /// </summary>
        /// <remarks>Publishes a user registration event upon successful registration. The method does not
        /// allow duplicate usernames.</remarks>
        /// <param name="request">The registration information for the new user. Must include a unique username and a valid email address.</param>
        /// <returns>A 201 Created response with the registered user if successful; a 400 Bad Request if the request is invalid;
        /// or a 409 Conflict if the username is already taken.</returns>
        [HttpPost]
        public async Task<IActionResult> Register([FromBody] RegisterUserRequest request)
        {
            if (!ModelState.IsValid) 
                return BadRequest(ModelState);

            var existing = await userRepository.GetByUsernameAsync(request.Username);
            if (existing != null)
                return Conflict(new { error = $"Username '{request.Username}' is already taken" });

            var user = new User
            {
                Id = Guid.NewGuid(),
                Username = request.Username,
                Email = request.Email,
                CreatedAt = DateTime.UtcNow
            };
            await userRepository.AddAsync(user);

            await bus.PublishAsync(new UserRegisteredEvent
            {
                UserId = user.Id,
                Username = user.Username,
                Email = user.Email,
                Timestamp = user.CreatedAt
            }, Topics.UserRegistered);

            logger.LogInformation("Registered user {UserId} ({Username})", user.Id, user.Username);
            return CreatedAtAction(nameof(Get), new { id = user.Id }, user);
        }
    }
}
