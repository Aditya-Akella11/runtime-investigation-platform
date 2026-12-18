import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, RouterLink } from '@angular/router';
import { InvestigationService, InvestigationItem, ProbeItem, ProbeResultItem, AuditEntryItem, ProbeMetricsItem } from '../../core/investigation.service';

@Component({
  selector: 'app-investigation-detail',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  template: `
    <div class="page-container" *ngIf="investigation; else loadingTpl">
      <header class="header">
        <a routerLink="/investigations" class="back-link">&larr; Back to Investigations</a>
        <div class="header-content">
          <h1>{{ investigation.title }}</h1>
          <span class="status-badge" [attr.data-status]="investigation.status">{{ investigation.status }}</span>
          <span class="status-badge approval-badge" [attr.data-status]="investigation.approvalStatus || 'Draft'">Approval: {{ investigation.approvalStatus || 'Draft' }}</span>
        </div>
        <p class="description">{{ investigation.description }}</p>
        <div class="meta">
          <span>Application: <strong>{{ investigation.applicationId }}</strong></span>
          <span>Created: {{ (investigation.createdAtUtc || investigation.createdAt) | date:'short' }}</span>
          <span *ngIf="investigation.approvedBy">Approved by: <strong>{{ investigation.approvedBy }}</strong></span>
          <span *ngIf="investigation.rejectionReason" class="text-danger">Reason: {{ investigation.rejectionReason }}</span>
        </div>
        <div class="approval-actions" style="margin-top: 0.75rem; display: flex; gap: 0.5rem;">
          <button *ngIf="!investigation.approvalStatus || investigation.approvalStatus === 'Draft' || investigation.approvalStatus === 'Rejected'" class="btn btn-primary" (click)="submitForApproval()">
            Submit for Approval
          </button>
          <button *ngIf="investigation.approvalStatus === 'PendingApproval'" class="btn btn-success" (click)="approve()">
            ✓ Approve Investigation
          </button>
          <button *ngIf="investigation.approvalStatus === 'PendingApproval'" class="btn btn-danger" (click)="reject()">
            ✕ Reject Investigation
          </button>
        </div>
      </header>

      <div class="content-grid">
        <!-- Probes section -->
        <section class="card probes-section">
          <div class="card-header">
            <h2>Active Probes ({{ probes.length }})</h2>
            <button class="btn btn-secondary" (click)="showAddProbeForm = !showAddProbeForm">
              {{ showAddProbeForm ? 'Cancel' : '+ Add Probe' }}
            </button>
          </div>

          <!-- Add probe form -->
          <div class="add-probe-form" *ngIf="showAddProbeForm">
            <h3>Configure Runtime Probe</h3>
            <div class="form-row">
              <div class="form-group">
                <label>Target Class</label>
                <input type="text" [(ngModel)]="newProbe.targetClass" placeholder="e.g. PaymentService" required />
              </div>
              <div class="form-group">
                <label>Target Method</label>
                <input type="text" [(ngModel)]="newProbe.targetMethod" placeholder="e.g. ProcessPayment" required />
              </div>
            </div>
            <div class="form-row">
              <div class="form-group">
                <label>Filter Condition (optional)</label>
                <input type="text" [(ngModel)]="newProbe.expression" placeholder="e.g. amount > 100" />
              </div>
              <div class="form-group">
                <label>Duration (minutes)</label>
                <input type="number" [(ngModel)]="newProbe.durationMinutes" min="1" max="120" />
              </div>
            </div>
            <div class="form-actions">
              <button class="btn btn-primary" (click)="createProbe()" [disabled]="!newProbe.targetClass || !newProbe.targetMethod">
                Save Probe
              </button>
            </div>
          </div>

          <!-- Probes table -->
          <table class="data-table" *ngIf="probes.length > 0; else noProbesTpl">
            <thead>
              <tr>
                <th>Target</th>
                <th>Type</th>
                <th>Status</th>
                <th>Expires</th>
                <th>Actions</th>
              </tr>
            </thead>
            <tbody>
              <tr *ngFor="let probe of probes">
                <td>
                  <strong>{{ probe.target }}</strong>
                  <div *ngIf="probe.expression" class="sub-text">Condition: {{ probe.expression }}</div>
                </td>
                <td><span class="type-badge">{{ probe.type }}</span></td>
                <td><span class="status-badge" [attr.data-status]="probe.status">{{ probe.status }}</span></td>
                <td>{{ probe.expiresAt | date:'shortTime' }}<div class="sub-text" *ngIf="probe.status === 'Active'">expires in {{ countdown(probe.expiresAt) }}</div></td>
                <td class="actions-cell">
                  <button *ngIf="probe.status === 'Pending' || probe.status === 'Draft'" class="btn btn-sm btn-success" (click)="activateProbe(probe.id)">
                    Activate
                  </button>
                  <button *ngIf="probe.status === 'Active'" class="btn btn-sm btn-danger" (click)="deactivateProbe(probe.id)">
                    Deactivate
                  </button>
                  <button class="btn btn-sm btn-outline" (click)="viewResults(probe.id)">
                    Results
                  </button>
                </td>
              </tr>
            </tbody>
          </table>
          <ng-template #noProbesTpl>
            <p class="empty-state">No probes configured for this investigation yet.</p>
          </ng-template>
        </section>

        <!-- Live Evidence/Results section -->
        <section class="card results-section" *ngIf="selectedProbeId">
          <div class="card-header">
            <h2>Probe Evidence ({{ results.length }})</h2>
            <button class="btn btn-sm btn-outline" (click)="refreshResults()">Refresh</button>
          </div>
          <div class="results-list" *ngIf="results.length > 0; else noResultsTpl">
            <div class="result-item" *ngFor="let res of results">
              <div class="result-header">
                <span class="result-method">{{ res.methodName }} <span class="source-badge" [attr.data-source]="res.source || 'simulated'">{{ (res.source || 'simulated') | uppercase }}</span></span>
                <span class="result-time">{{ res.capturedAtUtc | date:'mediumTime' }}</span>
              </div>
              <div class="result-args">
                <pre>{{ res.arguments | json }}</pre>
              </div>
              <div *ngIf="res.returnValue" class="result-return">
                <strong>Returned:</strong> {{ res.returnValue }}
              </div>
            </div>
          </div>
          <ng-template #noResultsTpl>
            <p class="empty-state">No execution evidence captured yet.</p>
          </ng-template>
        </section>

        <!-- Safety panel: overhead + redaction, simulated until real agent -->
        <section class="card safety-section" *ngIf="selectedProbeId">
          <div class="card-header">
            <h2>Safety &amp; Overhead <span class="source-badge" [attr.data-source]="metrics?.source || 'simulated'">{{ (metrics?.source || 'simulated') | uppercase }}</span></h2>
          </div>
          <p class="hint" *ngIf="(metrics?.source || 'simulated') === 'simulated'">
            Simulated values from the mock agent — not measured instrumentation overhead.
          </p>
          <div class="meta" *ngIf="metrics">
            <span>Captures: <strong>{{ metrics.callCount }}</strong></span>
            <span>Avg duration: <strong>{{ metrics.averageDurationMs | number:'1.0-0' }} ms</strong></span>
            <span>Exceptions: <strong>{{ metrics.exceptionCount }}</strong></span>
            <span>Redaction: <strong>sensitive parameters redacted in-agent</strong></span>
          </div>
          <p class="empty-state" *ngIf="!metrics">Select a probe and capture evidence to see safety metrics.</p>
        </section>

        <!-- Audit timeline -->
        <section class="card audit-section">
          <div class="card-header">
            <h2>Audit Timeline ({{ audit.length }})</h2>
            <button class="btn btn-sm btn-outline" (click)="loadAudit()">Refresh</button>
          </div>
          <ol class="audit-list" *ngIf="audit.length > 0; else noAuditTpl">
            <li *ngFor="let entry of audit">
              <span class="audit-event">{{ entry.eventType }}</span>
              <span class="audit-message">{{ entry.message }}</span>
              <span class="audit-time">{{ entry.createdAt | date:'mediumTime' }}</span>
            </li>
          </ol>
          <ng-template #noAuditTpl>
            <p class="empty-state">No audit entries yet for this investigation.</p>
          </ng-template>
        </section>
      </div>
    </div>

    <ng-template #loadingTpl>
      <div class="loading-state">
        <p>Loading investigation...</p>
      </div>
    </ng-template>
  `,
  styles: [`
    .page-container { padding: 1.5rem; max-width: 1200px; margin: 0 auto; }
    .back-link { color: #64748b; text-decoration: none; font-size: 0.875rem; display: inline-block; margin-bottom: 0.5rem; }
    .header-content { display: flex; align-items: center; gap: 1rem; }
    .header h1 { margin: 0; font-size: 1.75rem; color: #0f172a; }
    .description { color: #475569; margin: 0.5rem 0; }
    .meta { display: flex; gap: 2rem; font-size: 0.875rem; color: #64748b; margin-top: 0.5rem; }
    .content-grid { display: grid; grid-template-columns: 1fr; gap: 1.5rem; margin-top: 1.5rem; }
    .card { background: #fff; border: 1px solid #e2e8f0; border-radius: 8px; padding: 1.25rem; box-shadow: 0 1px 3px rgba(0,0,0,0.05); }
    .card-header { display: flex; justify-content: space-between; align-items: center; margin-bottom: 1rem; }
    .card-header h2 { margin: 0; font-size: 1.25rem; color: #1e293b; }
    .add-probe-form { background: #f8fafc; border: 1px solid #cbd5e1; border-radius: 6px; padding: 1rem; margin-bottom: 1.5rem; }
    .form-row { display: grid; grid-template-columns: 1fr 1fr; gap: 1rem; margin-bottom: 0.75rem; }
    .form-group label { display: block; font-size: 0.75rem; font-weight: 600; color: #475569; margin-bottom: 0.25rem; text-transform: uppercase; }
    .form-group input { width: 100%; padding: 0.5rem; border: 1px solid #cbd5e1; border-radius: 4px; font-size: 0.875rem; box-sizing: border-box; }
    .form-actions { display: flex; justify-content: flex-end; margin-top: 0.5rem; }
    .data-table { width: 100%; border-collapse: collapse; font-size: 0.875rem; }
    .data-table th, .data-table td { padding: 0.75rem; text-align: left; border-bottom: 1px solid #f1f5f9; }
    .data-table th { background: #f8fafc; color: #475569; font-weight: 600; }
    .sub-text { font-size: 0.75rem; color: #64748b; margin-top: 0.25rem; }
    .status-badge { padding: 0.25rem 0.6rem; border-radius: 9999px; font-size: 0.75rem; font-weight: 600; text-transform: uppercase; }
    .status-badge[data-status="Active"] { background: #dcfce7; color: #166534; }
    .status-badge[data-status="Pending"], .status-badge[data-status="Draft"] { background: #fef9c3; color: #854d0e; }
    .status-badge[data-status="Removed"], .status-badge[data-status="Expired"] { background: #f1f5f9; color: #475569; }
    .status-badge[data-status="Failed"] { background: #fee2e2; color: #991b1b; }
    .type-badge { background: #e0f2fe; color: #0369a1; padding: 0.2rem 0.5rem; border-radius: 4px; font-size: 0.75rem; }
    .btn { padding: 0.4rem 0.8rem; border-radius: 4px; font-size: 0.875rem; font-weight: 500; cursor: pointer; border: none; }
    .btn-primary { background: #2563eb; color: white; }
    .btn-secondary { background: #f1f5f9; color: #1e293b; border: 1px solid #cbd5e1; }
    .btn-outline { background: transparent; border: 1px solid #cbd5e1; color: #475569; }
    .btn-success { background: #16a34a; color: white; }
    .btn-danger { background: #dc2626; color: white; }
    .btn-sm { padding: 0.25rem 0.5rem; font-size: 0.75rem; margin-right: 0.4rem; }
    .results-list { display: flex; flex-direction: column; gap: 0.75rem; max-height: 400px; overflow-y: auto; }
    .result-item { background: #f8fafc; border-left: 3px solid #3b82f6; padding: 0.75rem; border-radius: 4px; }
    .result-header { display: flex; justify-content: space-between; font-size: 0.8125rem; font-weight: 600; }
    .result-args pre { margin: 0.5rem 0 0 0; font-size: 0.75rem; background: #0f172a; color: #38bdf8; padding: 0.5rem; border-radius: 4px; }
    .source-badge { font-size: .65rem; font-weight: 700; padding: .15rem .5rem; border-radius: 9999px; background: #fef9c3; color: #854d0e; }
    .source-badge[data-source="real"] { background: #dcfce7; color: #166534; }
    .hint { color: #b45309; font-size: .8125rem; }
    .audit-list { list-style: none; margin: 0; padding: 0; display: grid; gap: .5rem; }
    .audit-list li { display: flex; gap: .75rem; align-items: baseline; font-size: .8125rem; border-left: 3px solid #cbd5e1; padding-left: .75rem; }
    .audit-event { font-weight: 700; color: #1e293b; white-space: nowrap; }
    .audit-message { color: #475569; flex: 1; }
    .audit-time { color: #94a3b8; white-space: nowrap; }
    .empty-state { color: #94a3b8; font-style: italic; text-align: center; padding: 2rem; }
    .loading-state { text-align: center; padding: 4rem; color: #64748b; }
  `]
})
export class InvestigationDetailComponent implements OnInit, OnDestroy {
  private readonly route = inject(ActivatedRoute);
  private readonly investigationService = inject(InvestigationService);

  investigation: InvestigationItem | null = null;
  probes: ProbeItem[] = [];
  selectedProbeId: string | null = null;
  results: ProbeResultItem[] = [];
  audit: AuditEntryItem[] = [];
  metrics: ProbeMetricsItem | null = null;
  now = Date.now();
  private countdownTimer: ReturnType<typeof setInterval> | null = null;
  showAddProbeForm = false;

  newProbe = {
    probeType: 'Log',
    targetClass: '',
    targetMethod: '',
    expression: '',
    durationMinutes: 30
  };

  ngOnInit(): void {
    const id = this.route.snapshot.paramMap.get('id');
    if (id) {
      this.loadInvestigation(id);
    }
    this.countdownTimer = setInterval(() => this.now = Date.now(), 1000);
  }

  ngOnDestroy(): void {
    if (this.countdownTimer) {
      clearInterval(this.countdownTimer);
    }
  }

  countdown(expiresAt: string): string {
    const remainingMs = new Date(expiresAt).getTime() - this.now;
    if (remainingMs <= 0) {
      return 'expired';
    }
    const totalSeconds = Math.floor(remainingMs / 1000);
    const minutes = Math.floor(totalSeconds / 60);
    const seconds = totalSeconds % 60;
    return minutes > 0 ? `${minutes}m ${seconds}s` : `${seconds}s`;
  }

  loadAudit(): void {
    if (!this.investigation) return;
    const investigationId = this.investigation.id;
    const probeIds = this.probes.map(p => p.id);
    this.investigationService.getAudit().subscribe({
      next: entries => {
        this.audit = entries.filter(e =>
          e.subjectId === investigationId || probeIds.includes(e.subjectId));
      },
      error: () => this.audit = []
    });
  }

  loadInvestigation(id: string): void {
    this.investigationService.getInvestigation(id).subscribe({
      next: inv => {
        this.investigation = inv;
        this.loadProbes(id);
      },
      error: () => {
        // Fallback placeholder for development / mock
        this.investigation = {
          id,
          applicationId: 'PaymentApi',
          title: 'Payment Performance Investigation',
          description: 'Investigating high latency spikes on checkout flow',
          status: 'Active',
          createdAtUtc: new Date().toISOString()
        };
        this.loadProbes(id);
      }
    });
  }

  loadProbes(investigationId: string): void {
    this.investigationService.getProbes(investigationId).subscribe({
      next: p => { this.probes = p; this.loadAudit(); },
      error: () => this.probes = []
    });
  }

  createProbe(): void {
    if (!this.investigation) return;
    this.investigationService.addProbe(this.investigation.id, this.newProbe).subscribe({
      next: probe => {
        this.probes = [probe, ...this.probes];
        this.showAddProbeForm = false;
        this.newProbe.targetClass = '';
        this.newProbe.targetMethod = '';
        this.newProbe.expression = '';
      },
      error: err => alert('Failed to create probe: ' + (err.error?.error || err.message))
    });
  }

  activateProbe(probeId: string): void {
    this.investigationService.activateProbe(probeId).subscribe({
      next: updated => {
        const idx = this.probes.findIndex(p => p.id === probeId);
        if (idx >= 0) this.probes[idx] = updated;
      },
      error: err => alert('Activation failed: ' + (err.error?.error || err.message))
    });
  }

  deactivateProbe(probeId: string): void {
    this.investigationService.deactivateProbe(probeId).subscribe({
      next: updated => {
        const idx = this.probes.findIndex(p => p.id === probeId);
        if (idx >= 0) this.probes[idx] = updated;
      },
      error: err => alert('Deactivation failed: ' + (err.error?.error || err.message))
    });
  }

  viewResults(probeId: string): void {
    this.selectedProbeId = probeId;
    this.refreshResults();
    this.investigationService.getProbeMetrics(probeId).subscribe({
      next: m => this.metrics = m,
      error: () => this.metrics = null
    });
    this.loadAudit();
  }

  refreshResults(): void {
    if (!this.selectedProbeId) return;
    this.investigationService.getProbeResults(this.selectedProbeId).subscribe({
      next: res => this.results = res,
      error: () => this.results = []
    });
  }

  submitForApproval(): void {
    if (!this.investigation) return;
    this.investigationService.submitForApproval(this.investigation.id).subscribe({
      next: updated => {
        this.investigation = updated;
      },
      error: err => alert('Failed to submit for approval: ' + (err.error?.error || err.message))
    });
  }

  approve(): void {
    if (!this.investigation) return;
    this.investigationService.approveInvestigation(this.investigation.id).subscribe({
      next: updated => {
        this.investigation = updated;
      },
      error: err => alert('Failed to approve investigation: ' + (err.error?.error || err.message))
    });
  }

  reject(): void {
    if (!this.investigation) return;
    const reason = prompt('Please enter rejection reason:');
    if (!reason) return;
    this.investigationService.rejectInvestigation(this.investigation.id, reason).subscribe({
      next: updated => {
        this.investigation = updated;
      },
      error: err => alert('Failed to reject investigation: ' + (err.error?.error || err.message))
    });
  }
}
