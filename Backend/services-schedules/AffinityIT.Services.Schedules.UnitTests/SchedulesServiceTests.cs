using AffinityIT.Core.Models;
using AffinityIT.Core.Models.Controllers;
using AffinityIT.Core.Models.Errors;
using AffinityIT.Core.Models.Results;
using AffinityIT.Services.Schedules.Core.Entities;
using AffinityIT.Services.Schedules.DTO.Schedules;
using AffinityIT.Services.Schedules.Services;
using FluentAssertions;
using Mapster;
using NSubstitute;
using System.Net;
using System.Text.Json;

namespace AffinityIT.Services.Schedules.UnitTests.Services;

public class SchedulesServiceTests : TestBase
{
    private readonly SchedulesService _uut;
    private readonly ITestOutputHelper _testOutputHelper;

    public SchedulesServiceTests(ITestOutputHelper testOutputHelper)
    {
        _testOutputHelper = testOutputHelper;
        _uut = new(SchedulesRepositoryMock, SchedulesDaprServiceMock);

        TypeAdapterConfig<Job, JobDTO>.NewConfig()
            .Ignore(dest => dest.Data);
    }

    [Fact]
    public async Task Create_EntityNotInDB_ReturnsJobDTO()
    {
        //Arrange
        const string name = "Intended Create Test";
        const string schedule = "* 0 * * * *";
        Guid createdBy = Guid.NewGuid();

        var expectation = new JobDTO
        {
            Name = name,
            Schedule = "0 0 * * * *",
            Data = GetData(),
            Repeats = 1,
        };
        var dto = new CreateJobDTO
        {
            Name = name,
            Schedule = schedule,
            Data = GetData(),
            Repeats = 1
        };

        SchedulesDaprServiceMock.Create(Arg.Any<Job>(), CancellationToken.None)
            .Returns(new Result { IsSuccess = true });

        //Act
        var result = (await _uut.Create(dto, createdBy, CancellationToken.None)).Value;

        //Assert
        result.Should().BeEquivalentTo(expectation, opt => opt
            .Excluding(x => x.Id)
            .Excluding(x => x.CreatedAt)
            .Excluding(x => x.CreatedBy)
            .Excluding(x => x.LastExecutedAt));
    }

    [Fact]
    public async Task Create_WrongScheduleFormat_ReturnError()
    {
        //Arrange
        var dto = new CreateJobDTO
        {
            Name = "Invalid Schedule Test",
            Schedule = "invalid-schedule-format",
            Data = GetData(),
            Repeats = 1
        };

        var expectation = new Error("Invalid Schedule", System.Net.HttpStatusCode.BadRequest, "Schedule is invalid. Use a prefixed schedule like '@midnight', or use a Cron-Expression: '* * * * * *'", "Invalid Value");

        //Act
        var result = (await _uut.Create(dto, Guid.NewGuid(), CancellationToken.None)).Error;

        //Assert
        result.Should().BeEquivalentTo(expectation);
    }

    [Fact]
    public async Task Create_DaprException_ReturnsError()
    {
        //Arrange
        var expectation = new Error("Dapr Exception", HttpStatusCode.ServiceUnavailable, "Dapr Exception", "Dapr Exception");

        var dto = new CreateJobDTO
        {
            Name = "Dapr Fails Test",
            Schedule = "@midnight",
            Data = GetData()
        };

        SchedulesDaprServiceMock.Create(Arg.Any<Job>(), CancellationToken.None)
            .Returns(Result.Failure(expectation));

        //Act
        var result = (await _uut.Create(dto, Guid.NewGuid(), CancellationToken.None)).Error;

        //Assert
        result.Should().BeEquivalentTo(expectation);
    }

    [Fact]
    public async Task Get_EntityWithIdExist_ReturnsJobDTO()
    {
        //Arrange
        string name = "Intended GET Test";
        string schedule = "* * * * * *";
        DateTime createdAt = DateTime.Now;

        Guid id = Guid.NewGuid();
        Guid createdBy = Guid.NewGuid();

        var expectation = new JobDTO
        {
            Name = name,
            Schedule = schedule,
            Id = id,
            CreatedBy = createdBy
        };

        var job = new Job
        {
            Name = "Intended GET Test",
            Schedule = "* * * * * *",
            Id = id,
            CreatedBy = createdBy
        };

        SchedulesRepositoryMock.Get(id, CancellationToken.None)
            .Returns(Result<Job>.Success(job));

        //Act
        var result = (await _uut.Get(id, CancellationToken.None)).Value;

        //Assert
        result.Should().BeEquivalentTo(expectation, opt => opt
            .Excluding(x => x.CreatedAt)
            .Excluding(x => x.LastExecutedAt));
    }

    [Fact]
    public async Task Get_EntityWithDoesNotExist_ReturnsNotFoundError()
    {
        //Arrange
        Guid id = Guid.NewGuid();

        var expectation = new Error("Job not found", HttpStatusCode.NotFound, "The specified job does not exist.", "Not Found");

        SchedulesRepositoryMock.Get(id, CancellationToken.None)
            .Returns(Result<Job>.Failure(expectation));

        //Act
        var result = (await _uut.Get(id, CancellationToken.None)).Error;

        //Assert
        result.Should().BeEquivalentTo(expectation);
    }

    [Fact]
    public async Task GetPaged_DBContainsEntities_ReturnsPagedJobDTO()
    {
        //Arrange
        Guid id = Guid.NewGuid();
        const string name = "Intended GetPaged Test";
        const string schedule = "@midnight";


        var query = new QueryDTO
        {
            SearchTerm = "GetPaged",
            Page = 1,
            PageSize = 10
        };



        var job = new Job
        {
            Id = id,
            Name = name,
            Schedule = schedule
        };

        SchedulesRepositoryMock.GetPaged(query, CancellationToken.None)
            .Returns(new PagedResponse<Job>
            {
                PerPage = query.PageSize,
                CurrentPage = query.Page,
                LastPage = 1,
                Total = 1,
                Data = [job]
            });

        var expectation = new PagedResponse<JobDTO>
        {
            CurrentPage = query.Page,
            LastPage = 1,
            PerPage = query.PageSize,
            Total = 1,
            Data =
            [
                new JobDTO
                {
                    Id = id,
                    Name = name,
                    Schedule = schedule
                }
            ]
        };

        //Act
        var result = await _uut.GetPaged(query, CancellationToken.None);

        //Assert
        result.Should().BeEquivalentTo(expectation, opt => opt
            .Excluding(x => x.Data[0].CreatedAt)
            .Excluding(x => x.Data[0].LastExecutedAt));
    }

    [Fact]
    public async Task Update_EntityExistInDB_ReturnsUpdatedJobDTO()
    {
        //Arrange
        Guid id = Guid.NewGuid();
        Guid updatedBy = Guid.NewGuid();
        string name = "Intended UPDATE Test";
        string schedule = "* 0 * * * *";

        var dto = new UpdateJobDTO
        {
            Name = name,
            Schedule = schedule,
            Data = GetData()
        };

        var job = new Job
        {
            Id = id,
            Name = name,
            Schedule = "0 0 * * * *",
            CreatedBy = updatedBy
        };

        var expectation = new JobDTO
        {
            Id = id,
            Name = name,
            Schedule = "0 0 * * * *",
            Data = GetData(),
            CreatedBy = updatedBy
        };

        SchedulesDaprServiceMock.Create(Arg.Any<Job>(), CancellationToken.None)
            .Returns(new Result { IsSuccess = true });
        SchedulesRepositoryMock.Update(Arg.Any<Job>(), CancellationToken.None)
            .Returns(Result<Job>.Success(job));

        //Act
        var result = (await _uut.Update(id, updatedBy, dto, CancellationToken.None)).Value;

        //Assert
        result.Should().BeEquivalentTo(expectation, opt => opt
            .Excluding(x => x.CreatedAt)
            .Excluding(x => x.LastExecutedAt));
    }

    [Fact]
    public async Task Update_EntityDoesNotExistInDB_ReturnsNotFoundError()
    {
        //Arrange
        Guid id = Guid.NewGuid();
        Guid updatedBy = Guid.NewGuid();

        var dto = new UpdateJobDTO
        {
            Name = "Missing Entity Test",
            Schedule = "* * * * * *",
            Data = GetData()
        };

        var expectation = new Error("Job not found", HttpStatusCode.NotFound, "The specified job does not exist.", "Not Found");

        SchedulesDaprServiceMock.Create(Arg.Any<Job>(), CancellationToken.None)
            .Returns(new Result { IsSuccess = true });
        SchedulesRepositoryMock.Update(Arg.Any<Job>(), CancellationToken.None)
            .Returns(expectation);

        //Act
        var result = (await _uut.Update(id, updatedBy, dto, CancellationToken.None)).Error;

        //Assert
        result.Should().BeEquivalentTo(expectation);
    }

    [Fact]
    public async Task Update_WrongScheduleFormat_ReturnsError()
    {
        //Arrange
        Guid id = Guid.NewGuid();
        Guid updatedBy = Guid.NewGuid();

        var dto = new UpdateJobDTO
        {
            Name = "Invalid Schedule Format Test",
            Schedule = "invalid-schedule-format",
            Data = GetData()
        };

        var expectation = new Error("Invalid Schedule", HttpStatusCode.BadRequest, "Schedule is invalid. Use a prefixed schedule like '@midnight', or use a Cron-Expression: '* * * * * *'", "Invalid Value");

        //Act
        var result = (await _uut.Update(id, updatedBy, dto, CancellationToken.None)).Error;

        //Assert
        result.Should().BeEquivalentTo(expectation);
    }

    [Fact]
    public async Task Update_DaprException_ReturnsError()
    {
        //Arrange
        Guid id = Guid.NewGuid();
        Guid updatedBy = Guid.NewGuid();

        var expectation = new Error("Dapr Exception", HttpStatusCode.ServiceUnavailable, "Dapr Exception", "Dapr Exception");

        var dto = new UpdateJobDTO
        {
            Name = "Dapr Fails Test",
            Schedule = "@midnight",
            Data = GetData()
        };

        SchedulesDaprServiceMock.Create(Arg.Any<Job>(), CancellationToken.None)
            .Returns(Result.Failure(expectation));

        //Act
        var result = (await _uut.Update(id, updatedBy, dto, CancellationToken.None)).Error;

        //Assert
        result.Should().BeEquivalentTo(expectation);
    }

    private static JsonElement GetData()
    {
        var data = new
        {
           t = "test",
           message = "Test Message"
        };
        return JsonSerializer.SerializeToElement(data);
    }
}
