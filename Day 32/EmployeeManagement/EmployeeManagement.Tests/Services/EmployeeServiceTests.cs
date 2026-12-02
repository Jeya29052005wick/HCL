using EmployeeManagement.DTOs.Employee;
using EmployeeManagement.Models;
using EmployeeManagement.Repositories.Interfaces;
using EmployeeManagement.Services;
using Moq;

namespace EmployeeManagement.Tests.Services;

public class EmployeeServiceTests
{
    private readonly Mock<IEmployeeRepository> _repositoryMock = new();
    private readonly EmployeeService _sut;

    public EmployeeServiceTests()
    {
        _sut = new EmployeeService(_repositoryMock.Object);
    }

    [Fact]
    public async Task GetAllAsync_WhenEmployeesExist_ReturnsMappedEmployees()
    {
        // Arrange
        var employees = new List<Employee>
        {
            CreateEmployee(1, "Alice", "alice@example.com", 10, "Engineering"),
            CreateEmployee(2, "Bob", "bob@example.com", 20, "Human Resources")
        };
        _repositoryMock
            .Setup(repository => repository.GetAllAsync())
            .ReturnsAsync(employees);

        // Act
        var result = await _sut.GetAllAsync();

        // Assert
        Assert.Equal(2, result.Count);
        Assert.Equal(1, result[0].Id);
        Assert.Equal("Alice", result[0].Name);
        Assert.Equal("alice@example.com", result[0].Email);
        Assert.Equal(10, result[0].DepartmentId);
        Assert.Equal("Engineering", result[0].DepartmentName);
        Assert.Equal(2, result[1].Id);
        _repositoryMock.Verify(repository => repository.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task GetAllAsync_WhenRepositoryReturnsNoEmployees_ReturnsEmptyList()
    {
        // Arrange
        _repositoryMock
            .Setup(repository => repository.GetAllAsync())
            .ReturnsAsync([]);

        // Act
        var result = await _sut.GetAllAsync();

        // Assert
        Assert.Empty(result);
        _repositoryMock.Verify(repository => repository.GetAllAsync(), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WhenEmployeeExists_ReturnsMappedEmployee()
    {
        // Arrange
        var employee = CreateEmployee(1, "Alice", "alice@example.com", 10, "Engineering");
        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(employee.Id))
            .ReturnsAsync(employee);

        // Act
        var result = await _sut.GetByIdAsync(employee.Id);

        // Assert
        Assert.NotNull(result);
        Assert.Equal(employee.Id, result.Id);
        Assert.Equal(employee.Name, result.Name);
        Assert.Equal(employee.Email, result.Email);
        Assert.Equal(employee.Phone, result.Phone);
        Assert.Equal(employee.Address, result.Address);
        Assert.Equal(employee.DepartmentId, result.DepartmentId);
        Assert.Equal(employee.Department.Name, result.DepartmentName);
        Assert.Equal(employee.JoiningDate, result.JoiningDate);
        _repositoryMock.Verify(repository => repository.GetByIdAsync(employee.Id), Times.Once);
    }

    [Fact]
    public async Task GetByIdAsync_WhenEmployeeDoesNotExist_ReturnsNull()
    {
        // Arrange
        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(999))
            .ReturnsAsync((Employee?)null);

        // Act
        var result = await _sut.GetByIdAsync(999);

        // Assert
        Assert.Null(result);
        _repositoryMock.Verify(repository => repository.GetByIdAsync(999), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WithValidInput_TrimsValuesAndReturnsCreatedEmployee()
    {
        // Arrange
        var dto = new CreateEmployeeDto
        {
            Name = " Alice ",
            Email = " alice@example.com ",
            Phone = " 555-0100 ",
            Address = " 1 Main Street ",
            DepartmentId = 10,
            JoiningDate = new DateTime(2026, 1, 15)
        };
        var savedEmployee = CreateEmployee(
            1,
            "Alice",
            "alice@example.com",
            10,
            "Engineering",
            "555-0100",
            "1 Main Street",
            dto.JoiningDate);

        _repositoryMock
            .Setup(repository => repository.ExistsByEmailAsync("alice@example.com"))
            .ReturnsAsync(false);
        _repositoryMock
            .Setup(repository => repository.DepartmentExistsAsync(dto.DepartmentId))
            .ReturnsAsync(true);
        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(It.IsAny<int>()))
            .ReturnsAsync(savedEmployee);

        Employee? addedEmployee = null;
        _repositoryMock
            .Setup(repository => repository.AddAsync(It.IsAny<Employee>()))
            .Callback<Employee>(employee => addedEmployee = employee)
            .Returns(Task.CompletedTask);

        // Act
        var result = await _sut.CreateAsync(dto);

        // Assert
        Assert.NotNull(addedEmployee);
        Assert.Equal("Alice", addedEmployee.Name);
        Assert.Equal("alice@example.com", addedEmployee.Email);
        Assert.Equal("555-0100", addedEmployee.Phone);
        Assert.Equal("1 Main Street", addedEmployee.Address);
        Assert.Equal(dto.DepartmentId, addedEmployee.DepartmentId);
        Assert.Equal(dto.JoiningDate, addedEmployee.JoiningDate);
        Assert.Equal(savedEmployee.Id, result.Id);
        Assert.Equal(savedEmployee.Department.Name, result.DepartmentName);
        _repositoryMock.Verify(repository => repository.ExistsByEmailAsync("alice@example.com"), Times.Once);
        _repositoryMock.Verify(repository => repository.DepartmentExistsAsync(10), Times.Once);
        _repositoryMock.Verify(repository => repository.AddAsync(It.IsAny<Employee>()), Times.Once);
        _repositoryMock.Verify(repository => repository.GetByIdAsync(It.IsAny<int>()), Times.Once);
    }

    [Fact]
    public async Task CreateAsync_WhenEmailAlreadyExists_ThrowsInvalidOperationException()
    {
        // Arrange
        var dto = new CreateEmployeeDto
        {
            Name = "Alice",
            Email = " alice@example.com ",
            Phone = "555-0100",
            DepartmentId = 10,
            JoiningDate = DateTime.Today
        };
        _repositoryMock
            .Setup(repository => repository.ExistsByEmailAsync("alice@example.com"))
            .ReturnsAsync(true);

        // Act
        var action = () => _sut.CreateAsync(dto);

        // Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(action);
        Assert.Equal("Employee email already exists.", exception.Message);
        _repositoryMock.Verify(repository => repository.DepartmentExistsAsync(It.IsAny<int>()), Times.Never);
        _repositoryMock.Verify(repository => repository.AddAsync(It.IsAny<Employee>()), Times.Never);
    }

    [Fact]
    public async Task CreateAsync_WhenDepartmentDoesNotExist_ThrowsInvalidOperationException()
    {
        // Arrange
        var dto = new CreateEmployeeDto
        {
            Name = "Alice",
            Email = "alice@example.com",
            Phone = "555-0100",
            DepartmentId = 999,
            JoiningDate = DateTime.Today
        };
        _repositoryMock
            .Setup(repository => repository.ExistsByEmailAsync(dto.Email))
            .ReturnsAsync(false);
        _repositoryMock
            .Setup(repository => repository.DepartmentExistsAsync(dto.DepartmentId))
            .ReturnsAsync(false);

        // Act
        var action = () => _sut.CreateAsync(dto);

        // Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(action);
        Assert.Equal("Selected department does not exist.", exception.Message);
        _repositoryMock.Verify(repository => repository.AddAsync(It.IsAny<Employee>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_WhenEmployeeExists_UpdatesValuesAndReturnsMappedEmployee()
    {
        // Arrange
        var employee = CreateEmployee(1, "Alice", "alice@example.com", 10, "Engineering");
        var dto = new UpdateEmployeeDto
        {
            Name = " Updated Alice ",
            Email = "updated@example.com",
            Phone = " 555-0200 ",
            Address = " Updated address ",
            DepartmentId = 20,
            JoiningDate = new DateTime(2026, 2, 1)
        };
        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(employee.Id))
            .ReturnsAsync(employee);
        _repositoryMock
            .Setup(repository => repository.ExistsByEmailAsync(dto.Email))
            .ReturnsAsync(false);
        _repositoryMock
            .Setup(repository => repository.DepartmentExistsAsync(dto.DepartmentId))
            .ReturnsAsync(true);

        // Act
        var result = await _sut.UpdateAsync(employee.Id, dto);

        // Assert
        Assert.NotNull(result);
        Assert.Equal("Updated Alice", employee.Name);
        Assert.Equal("updated@example.com", employee.Email);
        Assert.Equal("555-0200", employee.Phone);
        Assert.Equal("Updated address", employee.Address);
        Assert.Equal(20, employee.DepartmentId);
        Assert.Equal(dto.JoiningDate, employee.JoiningDate);
        Assert.Equal("Engineering", result.DepartmentName);
        _repositoryMock.Verify(repository => repository.GetByIdAsync(employee.Id), Times.Once);
        _repositoryMock.Verify(repository => repository.ExistsByEmailAsync(dto.Email), Times.Once);
        _repositoryMock.Verify(repository => repository.DepartmentExistsAsync(dto.DepartmentId), Times.Once);
        _repositoryMock.Verify(repository => repository.UpdateAsync(employee), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenEmployeeDoesNotExist_ReturnsNullAndDoesNotUpdate()
    {
        // Arrange
        var dto = new UpdateEmployeeDto
        {
            Name = "Alice",
            Email = "alice@example.com",
            Phone = "555-0100",
            DepartmentId = 10,
            JoiningDate = DateTime.Today
        };
        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(999))
            .ReturnsAsync((Employee?)null);

        // Act
        var result = await _sut.UpdateAsync(999, dto);

        // Assert
        Assert.Null(result);
        _repositoryMock.Verify(repository => repository.UpdateAsync(It.IsAny<Employee>()), Times.Never);
        _repositoryMock.Verify(repository => repository.ExistsByEmailAsync(It.IsAny<string>()), Times.Never);
        _repositoryMock.Verify(repository => repository.DepartmentExistsAsync(It.IsAny<int>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_WhenChangingToExistingEmail_ThrowsInvalidOperationException()
    {
        // Arrange
        var employee = CreateEmployee(1, "Alice", "alice@example.com", 10, "Engineering");
        var dto = new UpdateEmployeeDto
        {
            Name = "Alice",
            Email = "other@example.com",
            Phone = "555-0100",
            DepartmentId = 10,
            JoiningDate = DateTime.Today
        };
        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(employee.Id))
            .ReturnsAsync(employee);
        _repositoryMock
            .Setup(repository => repository.ExistsByEmailAsync(dto.Email))
            .ReturnsAsync(true);

        // Act
        var action = () => _sut.UpdateAsync(employee.Id, dto);

        // Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(action);
        Assert.Equal("Employee email already exists.", exception.Message);
        _repositoryMock.Verify(repository => repository.DepartmentExistsAsync(It.IsAny<int>()), Times.Never);
        _repositoryMock.Verify(repository => repository.UpdateAsync(It.IsAny<Employee>()), Times.Never);
    }

    [Fact]
    public async Task UpdateAsync_WhenEmailOnlyDiffersByCase_DoesNotCheckDuplicateEmail()
    {
        // Arrange
        var employee = CreateEmployee(1, "Alice", "alice@example.com", 10, "Engineering");
        var dto = new UpdateEmployeeDto
        {
            Name = "Alice Updated",
            Email = "ALICE@EXAMPLE.COM",
            Phone = "555-0100",
            DepartmentId = 10,
            JoiningDate = DateTime.Today
        };
        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(employee.Id))
            .ReturnsAsync(employee);
        _repositoryMock
            .Setup(repository => repository.DepartmentExistsAsync(dto.DepartmentId))
            .ReturnsAsync(true);

        // Act
        await _sut.UpdateAsync(employee.Id, dto);

        // Assert
        _repositoryMock.Verify(repository => repository.ExistsByEmailAsync(It.IsAny<string>()), Times.Never);
        _repositoryMock.Verify(repository => repository.UpdateAsync(employee), Times.Once);
    }

    [Fact]
    public async Task UpdateAsync_WhenDepartmentDoesNotExist_ThrowsInvalidOperationException()
    {
        // Arrange
        var employee = CreateEmployee(1, "Alice", "alice@example.com", 10, "Engineering");
        var dto = new UpdateEmployeeDto
        {
            Name = "Alice",
            Email = "alice@example.com",
            Phone = "555-0100",
            DepartmentId = 999,
            JoiningDate = DateTime.Today
        };
        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(employee.Id))
            .ReturnsAsync(employee);
        _repositoryMock
            .Setup(repository => repository.DepartmentExistsAsync(dto.DepartmentId))
            .ReturnsAsync(false);

        // Act
        var action = () => _sut.UpdateAsync(employee.Id, dto);

        // Assert
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(action);
        Assert.Equal("Selected department does not exist.", exception.Message);
        _repositoryMock.Verify(repository => repository.UpdateAsync(It.IsAny<Employee>()), Times.Never);
    }

    [Fact]
    public async Task DeleteAsync_WhenEmployeeExists_DeletesEmployeeAndReturnsTrue()
    {
        // Arrange
        var employee = CreateEmployee(1, "Alice", "alice@example.com", 10, "Engineering");
        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(employee.Id))
            .ReturnsAsync(employee);

        // Act
        var result = await _sut.DeleteAsync(employee.Id);

        // Assert
        Assert.True(result);
        _repositoryMock.Verify(repository => repository.GetByIdAsync(employee.Id), Times.Once);
        _repositoryMock.Verify(repository => repository.DeleteAsync(employee), Times.Once);
    }

    [Fact]
    public async Task DeleteAsync_WhenEmployeeDoesNotExist_ReturnsFalseAndDoesNotDelete()
    {
        // Arrange
        _repositoryMock
            .Setup(repository => repository.GetByIdAsync(999))
            .ReturnsAsync((Employee?)null);

        // Act
        var result = await _sut.DeleteAsync(999);

        // Assert
        Assert.False(result);
        _repositoryMock.Verify(repository => repository.DeleteAsync(It.IsAny<Employee>()), Times.Never);
    }

    private static Employee CreateEmployee(
        int id,
        string name,
        string email,
        int departmentId,
        string departmentName,
        string phone = "555-0100",
        string? address = "1 Main Street",
        DateTime? joiningDate = null)
    {
        return new Employee
        {
            Id = id,
            Name = name,
            Email = email,
            Phone = phone,
            Address = address,
            DepartmentId = departmentId,
            JoiningDate = joiningDate ?? new DateTime(2025, 1, 1),
            Department = new Department
            {
                Id = departmentId,
                Name = departmentName
            }
        };
    }
}
