import { APIRequestService, HTTPRequestParameters, PagedResponseDTO } from "@affinity-it/core-ng";
import { inject, Injectable } from "@angular/core";
import { Observable } from "rxjs";
import { CreateJobDTO } from "./schedules/create-job-dto";
import { JobDTO } from "./schedules/job-dto";
import { LogDTO } from "./schedules/log-dto";

@Injectable({
  providedIn: "root"
})
export class SchedulesAPIClientService {
  private readonly baseUrl = "schedules/v1/schedules";
  private readonly apiRequestService: APIRequestService = inject(APIRequestService);

  public createSchedule(schedule: CreateJobDTO): Observable<JobDTO> {
    return this.apiRequestService.post(this.baseUrl, schedule);
  }

  public getSchedule(id: string): Observable<JobDTO> {
    return this.apiRequestService.get(`${this.baseUrl}/${id}`);
  }

  public getSchedules(
    page: number,
    pageSize: number,
    searchQuery: string | null
  ): Observable<PagedResponseDTO<JobDTO>> {
    const queryParams = new HTTPRequestParameters({ page, pageSize });
    queryParams.setParam("SearchTerm", searchQuery);

    return this.apiRequestService.get(this.baseUrl, queryParams);
  }

  public getLogsByJobId(jobId: string, page: number, pageSize: number, searchQuery: string | null): Observable<PagedResponseDTO<LogDTO>> {
    const queryParams = new HTTPRequestParameters({ page, pageSize });
    queryParams.setParam("SearchTerm", searchQuery);

    return this.apiRequestService.get(`${this.baseUrl}/${jobId}/logs`, queryParams);
  }

  public updateSchedule(id: string, schedule: CreateJobDTO): Observable<JobDTO> {
    return this.apiRequestService.put(`${this.baseUrl}/${id}`, schedule);
  }

  public deleteSchedule(id: string): Observable<void> {
    return this.apiRequestService.delete(`${this.baseUrl}/${id}`);
  }
}
