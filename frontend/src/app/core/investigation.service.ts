import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { apiBaseUrl } from './api-config';

export interface InvestigationItem {
  id: string;
  applicationId: string;
  title: string;
  description: string;
  status: string;
  createdAtUtc?: string;
  createdAt?: string;
  tenantId?: string;
  createdBy?: string;
  approvalStatus?: string;
  approvedBy?: string;
  rejectionReason?: string;
  approvedAt?: string;
}

export interface ProbeItem {
  id: string;
  investigationId: string;
  type: string;
  target: string;
  expression?: string;
  status: string;
  createdAt: string;
  expiresAt: string;
}

export interface AuditEntryItem {
  sequence: number;
  id: string;
  eventType: string;
  subjectId: string;
  message: string;
  createdAt: string;
}

export interface ProbeMetricsItem {
  probeId: string;
  callCount: number;
  totalDurationMs: number;
  exceptionCount: number;
  averageDurationMs: number;
  lastUpdated: string;
  source?: string;
}

export interface ProbeResultItem {
  id: string;
  probeId: string;
  correlationId: string;
  methodName: string;
  arguments: Record<string, string>;
  returnValue?: string;
  durationMs: number;
  capturedAtUtc: string;
  /** "simulated" (mock/demo) or "real" (runtime agent). */
  source?: string;
}

@Injectable({ providedIn: 'root' })
export class InvestigationService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = apiBaseUrl();

  getInvestigations(): Observable<InvestigationItem[]> {
    return this.http.get<InvestigationItem[]>(`${this.baseUrl}/investigations`);
  }

  getInvestigation(id: string): Observable<InvestigationItem> {
    return this.http.get<InvestigationItem>(`${this.baseUrl}/investigations/${id}`);
  }

  createInvestigation(payload: { applicationId: string; title: string; description: string }): Observable<InvestigationItem> {
    return this.http.post<InvestigationItem>(`${this.baseUrl}/investigations`, payload);
  }

  getProbes(investigationId: string): Observable<ProbeItem[]> {
    return this.http.get<ProbeItem[]>(`${this.baseUrl}/investigations/${investigationId}/probes`);
  }

  addProbe(investigationId: string, payload: { probeType?: string; targetClass: string; targetMethod: string; expression?: string; durationMinutes?: number }): Observable<ProbeItem> {
    return this.http.post<ProbeItem>(`${this.baseUrl}/investigations/${investigationId}/probes`, payload);
  }

  activateProbe(probeId: string, application = 'PaymentApi'): Observable<ProbeItem> {
    return this.http.post<ProbeItem>(`${this.baseUrl}/probes/${probeId}/activate?application=${application}`, {});
  }

  deactivateProbe(probeId: string, reason = 'Operator deactivated'): Observable<ProbeItem> {
    return this.http.post<ProbeItem>(`${this.baseUrl}/probes/${probeId}/deactivate?reason=${encodeURIComponent(reason)}`, {});
  }

  getProbeResults(probeId: string, limit = 100): Observable<ProbeResultItem[]> {
    return this.http.get<ProbeResultItem[]>(`${this.baseUrl}/probes/${probeId}/results?limit=${limit}`);
  }

  submitForApproval(id: string): Observable<InvestigationItem> {
    return this.http.post<InvestigationItem>(`${this.baseUrl}/investigations/${id}/submit`, {});
  }

  approveInvestigation(id: string, adminId?: string): Observable<InvestigationItem> {
    return this.http.post<InvestigationItem>(`${this.baseUrl}/investigations/${id}/approve`, { adminId });
  }

  rejectInvestigation(id: string, reason: string, adminId?: string): Observable<InvestigationItem> {
    return this.http.post<InvestigationItem>(`${this.baseUrl}/investigations/${id}/reject`, { reason, adminId });
  }

  getAudit(subjectId?: string): Observable<AuditEntryItem[]> {
    const query = subjectId ? `?subjectId=${encodeURIComponent(subjectId)}` : '';
    return this.http.get<AuditEntryItem[]>(`${this.baseUrl}/audit${query}`);
  }

  getProbeMetrics(probeId: string): Observable<ProbeMetricsItem> {
    return this.http.get<ProbeMetricsItem>(`${this.baseUrl}/probes/${probeId}/metrics`);
  }

  createFromTemplate(payload: { templateId: string; applicationId: string; title?: string; description?: string }): Observable<any> {
    return this.http.post<any>(`${this.baseUrl}/investigations/from-template`, payload);
  }
}
