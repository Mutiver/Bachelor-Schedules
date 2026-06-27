using AffinityIT.Services.Schedules.Core.Entities;
using AffinityIT.Services.Schedules.Core.Enums;
using AffinityIT.Services.Schedules.DTO.Schedules;
using AffinityIT.Services.Schedules.IntegrationTests.Setup;
using FluentAssertions;
using MongoDB.Driver;
using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace AffinityIT.Services.Schedules.IntegrationTests.Controllers;

public class JobHandlerControllerTests(ApiWebApplicationFactory webApplicationFactory) : TestBase(webApplicationFactory)
{
    private const string ControllerPath = "/events/v1/jobhandler";
    private Guid UserId = webApplicationFactory.UserId;

    [Fact]
    public async Task ManualExecution_JobExists_CreatesSuccessLog()
    {
        // Arrange
        Guid id = Guid.NewGuid();
        var job = new Job
        {
            Id = id,
            Name = "Manual Execution Job Test",
            Schedule = "@midnight",
            Data = GetData().GetRawText(),
            CreatedBy = UserId
        };

        await JobCollection.InsertOneAsync(job, new InsertOneOptions(), TestContext.Current.CancellationToken);

        var expectation = new Log
        {
            JobId = id,
            LogType = LogType.Success,
            Message = "Test Message"
        };

        // Act
        var response = await Client.PostAsJsonAsync($"{ControllerPath}/manual-execution", new ExecuteJobDTO { Id = id}, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var filter = Builders<Log>.Filter.Eq(l => l.JobId, id);
        var log = await LogCollection.Find(filter).FirstOrDefaultAsync(TestContext.Current.CancellationToken);
        log.Should().BeEquivalentTo(expectation);
    }

    [Fact]
    public async Task ManualExecution_JobFails_CreatesRetryJob()
    {
        // Arrange
        Guid id = Guid.NewGuid();
        Job failJob = new Job
        {
            Id = id,
            Name = "Failing Job",
            Schedule = "@midnight",
            Data = JsonSerializer.Serialize(new
            {
                t = "httppost",
                url = "http://nonexistent.url/test",
            }),
            CreatedBy = UserId
        };

        await JobCollection.InsertOneAsync(failJob, new InsertOneOptions(), TestContext.Current.CancellationToken);

        Job expectation = new Job
        {
            Name = "Retry - " + failJob.Name,
            Schedule = "0 0/15 * * * *",
            Data = JsonSerializer.Serialize(new
            {
                type = "retry",
                originalJobId = failJob.Id
            }),
            Repeats = 5
        };

        var tempex = new Job[] { expectation, failJob };

        // Act
        var response = await Client.PostAsJsonAsync($"{ControllerPath}/manual-execution", new ExecuteJobDTO { Id = id }, TestContext.Current.CancellationToken);

        // Assert
        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var filter = Builders<Job>.Filter.Eq(j => j.Name, "Retry - Failing Job");

        var retryJob = await JobCollection.Find(filter).FirstOrDefaultAsync(TestContext.Current.CancellationToken);

        retryJob.Should().BeEquivalentTo(expectation, opt => opt.Excluding(j => j.Id));
    }

    [Fact]
    public async Task ManualExecution_RetryJobExists_CreatesSuccessLogs()
    {
        // Arrange
        Guid originalJobId = Guid.NewGuid();
        Guid retryJobId = Guid.NewGuid();

        Job originalJob = new()
        {
            Id = originalJobId,
            Name = "Original Job",
            Schedule = "@midnight",
            Data = GetData().GetRawText()
        };
        Job retryJob = new()
        {
            Id = retryJobId,
            Name = "Retry - " + originalJob.Name,
            Schedule = "0 0/15 * * * *",
            Data = JsonSerializer.Serialize(new
            {
                type = "retry",
                originalJobId = originalJobId
            }),
            Repeats = 5
        };

        await JobCollection.InsertManyAsync(new[] { originalJob, retryJob }, new InsertManyOptions(), TestContext.Current.CancellationToken);

        // Retry Job should have been deleted after successful execution
        var jobExpectations = new[]
        {
            originalJob
        };
        jobExpectations[0].LogStatus = LogType.Success;

        var logExpectations = new[]
        {
            new Log
            {
                JobId = originalJobId,
                LogType = LogType.Success,
                Message = "Test Message"
            },
            new Log
            {
                JobId = originalJobId,
                LogType = LogType.Success,
                Message = "Retry job succeeded after: 1 retries"
            }
        };

        // Act
        var response = await Client.PostAsJsonAsync($"{ControllerPath}/manual-execution", new ExecuteJobDTO { Id = retryJobId}, TestContext.Current.CancellationToken);

        // Assert
        var logFilter = Builders<Log>.Filter.In(l => l.JobId, new[] { originalJobId, retryJobId });
        var jobFilter = Builders<Job>.Filter.In(l => l.Id, new[] { originalJobId, retryJobId });

        var jobs = await JobCollection.Find(jobFilter).ToListAsync(TestContext.Current.CancellationToken);
        jobs.Should().BeEquivalentTo(jobExpectations);
        var logs = await LogCollection.Find(logFilter).ToListAsync(TestContext.Current.CancellationToken);
        logs.Should().BeEquivalentTo(logExpectations, opt => opt
            .Excluding(l => l.LoggedAt));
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
