import { LogType } from "./log-type";

export interface LogDTO {
  jobId: string;
  message: string;
  logType: LogType;
  loggedAt: Date;
}