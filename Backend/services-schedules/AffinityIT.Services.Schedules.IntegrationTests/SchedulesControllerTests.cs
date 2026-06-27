using AffinityIT.Core.Models;
using AffinityIT.Core.Models.Controllers;
using AffinityIT.Core.Models.Errors.Types;
using AffinityIT.Services.Schedules.Core.Entities;
using AffinityIT.Services.Schedules.Core.Enums;
using AffinityIT.Services.Schedules.DTO.Schedules;
using AffinityIT.Services.Schedules.IntegrationTests.Setup;
using AffinityIT.Tools.Tests.Extensions;
using FluentAssertions;
using MongoDB.Driver;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AffinityIT.Services.Schedules.IntegrationTests.Controllers;

public class SchedulesControllerTests(ApiWebApplicationFactory webApplicationFactory) : TestBase(webApplicationFactory)
{
    private const string ControllerPath = "/api/v1/schedules";
    private Guid UserId = webApplicationFactory.UserId;

    [Fact]
    public async Task Create_EntityNotInDb_ReturnsJobDTOAnd201Created()
    {
        // Arrange
        string name = "Create Job Test";
        string schedule = "* 0 * * * *";
        var data = GetData();

        var body = new CreateJobDTO
        {
            Name = name,
            Schedule = schedule,
            Data = data
        };

        var expecation = new JobDTO
        {
            Name = name,
            Schedule = "0 0 * * * *",
            Data = data,
            CreatedBy = UserId
        };

        // Act
        var response = await Client.PostAsJsonAsync(ControllerPath, body, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        
        var result = await response.ReadAsAsync<JobDTO>();
        result.Should().BeEquivalentTo(expecation, opt => opt
            .Excluding(x => x.Id)
            .Excluding(x => x.CreatedAt)
            .Excluding(x => x.LastExecutedAt));

        var job = await JobCollection.Find(Builders<Job>.Filter.Empty).FirstOrDefaultAsync(TestContext.Current.CancellationToken);
        job.Should().NotBeNull();
    }

    [Fact]
    public async Task Get_EntityExistInDb_ReturnsJobDTOAnd200OK()
    {
        // Arrange
        string name = "Get Job Test";
        Guid id = Guid.NewGuid();
        string schedule = "@midnight";
        var data = GetData();

        var job = new Job
        {
            Id = id,
            Name = name,
            Schedule = schedule,
            Data = GetData().GetRawText(),
            CreatedBy = UserId
        };

        var expectation = new JobDTO
        {
            Id = id,
            Name = name,
            Schedule = schedule,
            Data = JsonSerializer.Deserialize<JsonElement>(data),
            CreatedBy = UserId
        };
        await JobCollection.InsertOneAsync(job, new InsertOneOptions(), TestContext.Current.CancellationToken);

        // Act
        var response = await Client.GetAsync($"{ControllerPath}/{id}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.ReadAsAsync<JobDTO>();
        result.Should().BeEquivalentTo(expectation, opt => opt
            .Excluding(x => x.Data)
            .Excluding(x => x.CreatedAt)
            .Excluding(x => x.LastExecutedAt));
        result.Data.Should().BeEquivalentTo(expectation.Data);
    }

    [Fact]
    public async Task Get_EntityDoesNotExistInDb_ReturnsNotFoundErrorAnd404NotFound()
    {
        // Arrange
        var id = Guid.NewGuid();

        var expectation = new NotFoundError(id);

        // Act
        var response = await Client.GetAsync($"{ControllerPath}/{id}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);

        var result = await response.ReadAsErrorAsync<NotFoundError>();
        result.Should().BeEquivalentTo(expectation);
    }

    [Fact]
    public async Task GetPaged_EntitiesExistInDb_ReturnsListOfJobDTOAnd200OK()
    {
        // Arrange
        DateTime createdAt = DateTime.Now;
        DateTime lastExecutedAt = DateTime.Now;

        var query = new QueryDTO
        {
            SearchTerm = "job",
            Page = 1,
            PageSize = 10
        };

        var job1 = new Job
        {
            Id = Guid.NewGuid(),
            Name = "Get All Job Test 1",
            Schedule = "@midnight",
            Data = GetData().GetRawText(),
            CreatedBy = UserId,
            CreatedAt = createdAt,
            LastExecutedAt = lastExecutedAt
        };

        var job2 = new Job
        {
            Id = Guid.NewGuid(),
            Name = "Get All Job Test 2",
            Schedule = "@hourly",
            Data = GetData().GetRawText(),
            CreatedBy = UserId,
            CreatedAt = createdAt,
            LastExecutedAt = lastExecutedAt
        };

        var expectation = new PagedResponse<JobDTO>
        {
            CurrentPage = query.Page,
            LastPage = 1,
            PerPage = query.PageSize,
            Total = 2,
            Data =
            [
                new JobDTO
                {
                    Id = job1.Id,
                    Name = job1.Name,
                    Schedule = job1.Schedule,
                    Data = JsonSerializer.Deserialize<JsonElement>(job1.Data),
                    CreatedBy = UserId,
                    CreatedAt = createdAt,
                    LastExecutedAt = lastExecutedAt
                },
                new JobDTO
                {
                    Id = job2.Id,
                    Name = job2.Name,
                    Schedule = job2.Schedule,
                    Data = JsonSerializer.Deserialize<JsonElement>(job2.Data),
                    CreatedBy = UserId,
                    CreatedAt = createdAt,
                    LastExecutedAt = lastExecutedAt
                }
            ]
           
        };

        await JobCollection.InsertManyAsync(new[] { job1, job2 }, new InsertManyOptions(), TestContext.Current.CancellationToken);

        // Act
        var response = await Client.GetAsync($"{ControllerPath}?page={query.Page}&pageSize={query.PageSize}&searchTerm={query.SearchTerm}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.ReadAsAsync<PagedResponse<JobDTO>>();

        result.Should().BeEquivalentTo(expectation, opt => opt
            .For(d => d.Data).Exclude(j => j.Data)
        );
    }

    [Fact]
    public async Task GetLogsPagedByJobId_EntitiesExistInDb_ReturnsListOfLogDTOAnd200OK()
    {
        // Arrange
        Guid jobId = Guid.NewGuid();
        DateTime lastLoggedAt = DateTime.Now;

        var query = new QueryDTO
        {
            SearchTerm = "success",
            Page = 1,
            PageSize = 10
        };

        var log1 = new Log
        {
            JobId = jobId,
            LogType = LogType.Success,
            Message = "Job executed",
            LoggedAt = lastLoggedAt
        };
        var log2 = new Log
        {
            JobId = jobId,
            LogType = LogType.Failure,
            Message = "Job failed successfully", // Intentional wording for search term match
            LoggedAt = lastLoggedAt
        };
        var log3 = new Log
        {
            JobId = Guid.NewGuid(),
            LogType = LogType.Success,
            Message = "Other job success log",
            LoggedAt = lastLoggedAt
        };
        var log4 = new Log
        {
            JobId = jobId,
            LogType = LogType.Error,
            Message = "Error occurred",
            LoggedAt = lastLoggedAt
        };

        await LogCollection.InsertManyAsync(new[] { log1, log2, log3, log4 }, new InsertManyOptions(), TestContext.Current.CancellationToken);

        var expectation = new PagedResponse<LogDTO>
        {
            CurrentPage = query.Page,
            LastPage = 1,
            PerPage = query.PageSize,
            Total = 1,
            Data =
            [
                new LogDTO
                {
                    JobId = log2.JobId,
                    LogType = log2.LogType,
                    Message = log2.Message,
                    LoggedAt = log2.LoggedAt
                }
            ]
        };

        // Act
        var response = await Client.GetAsync($"{ControllerPath}/{jobId}/logs?page={query.Page}&pageSize={query.PageSize}&searchTerm={query.SearchTerm}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.ReadAsAsync<PagedResponse<LogDTO>>();

        result.Should().BeEquivalentTo(expectation);
    }

    [Fact]
    public async Task Update_EntityExists_ReturnsJobDTOAnd200OK()
    {
        // Arrange
        Guid id = Guid.NewGuid();
        string schedule = "@midnight";
        string updatedName = "Update Job Test - Updated";
        var data = GetData();

        var job = new Job
        {
            Id = id,
            Name = "Update Job Test - Not Updated",
            Schedule = "* * * * * *",
            Data = data.ToString(),
            CreatedBy = UserId
        };

        var updateDto = new UpdateJobDTO
        {
            Name = updatedName,
            Schedule = schedule,
            Data = data,
        };

        var expectation = new JobDTO
        {
            Id = id,
            Name = updatedName,
            Schedule = schedule,
            Data = data,
            CreatedBy = UserId
        };

        await JobCollection.InsertOneAsync(job, new InsertOneOptions(), TestContext.Current.CancellationToken);

        // Act
        var response = await Client.PutAsJsonAsync($"{ControllerPath}/{job.Id}", updateDto, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var result = await response.ReadAsAsync<JobDTO>();
        result.Should().BeEquivalentTo(expectation, opt => opt
            .Excluding(x => x.CreatedAt)
            .Excluding(x => x.LastExecutedAt));
    }

    [Fact]
    public async Task Update_EntityDoesNotExist_ReturnsNotFoundErrorAnd404NotFound()
    {
        // Arrange
        var updateDto = new JobDTO
        {
            Id = Guid.NewGuid(),
            Name = "Update Non Existant Job Test",
            Schedule = "@midnight",
            Data = GetData(),
            CreatedBy = UserId
        };

        // Act
        var response = await Client.PutAsJsonAsync($"{ControllerPath}/{updateDto.Id}", updateDto, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Delete_EntityExists_DeletesFromDbAndReturns204NoContent()
    {
        // Arrange
        Guid id = Guid.NewGuid();

        var job = new Job
        {
            Id = id,
            Name = "Delete Job Test",
            Schedule = "@midnight",
            Data = GetData().GetRawText(),
            CreatedBy = UserId
        };

        var logs = new[]
        {
            new Log
            {
                JobId = id,
                LogType = LogType.Success,
                Message = "Job executed"
            },
            new Log
            {
                JobId = id,
                LogType = LogType.Failure,
                Message = "Job failed"
            }
        };

        await JobCollection.InsertOneAsync(job, new InsertOneOptions(), TestContext.Current.CancellationToken);
        await LogCollection.InsertManyAsync(logs, new InsertManyOptions(), TestContext.Current.CancellationToken);

        // Act
        var response = await Client.DeleteAsync($"{ControllerPath}/{job.Id}", TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.NoContent);

        (await JobCollection.Find(_ => true).ToListAsync(TestContext.Current.CancellationToken)).Should().BeEmpty();
        (await LogCollection.Find(_ => true).ToListAsync(TestContext.Current.CancellationToken)).Should().BeEmpty();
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
