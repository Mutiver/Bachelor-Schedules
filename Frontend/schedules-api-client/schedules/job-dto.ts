import { LogType } from "./log-type";

export enum JobTypes {
  Test = "test",
  HttpPost = "httppost",
  HttpGet = "httpget"
}

export interface DataObject {
  type: JobTypes;
  message: string | null;
  url: string | null;
  timeout: string | null;
  originalJobId: string | null;
}

export interface JobDTO {
  id: string;
  name: string;
  schedule: string;
  data: DataObject;
  repeats: number | null;
  ttl: Date | null; // Time To Live, a date when the schedule will expire
  createdBy: string | null;
  createdAt: Date;
  logStatus: LogType;
  lastExecutedAt: Date;
}
