import { APIRequestService } from "@affinity-it/core-ng";
import { inject, Injectable } from "@angular/core";
import { Observable } from "rxjs";



@Injectable({
  providedIn: "root"
})
export class JobHandlerAPIClientService {
  private readonly baseUrl = "schedules/v1/jobhandler";
  private readonly apiRequestService: APIRequestService = inject(APIRequestService);

  public manualJobExecution(scheduleId: string): Observable<void> {
    return this.apiRequestService.post(`${this.baseUrl}/${scheduleId}`, null);
  }
}