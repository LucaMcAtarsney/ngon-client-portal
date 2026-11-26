import { useEffect, useRef, useState, type FormEvent } from 'react'
import { Link, useParams } from 'react-router-dom'
import { documentsApi, projectsApi, aiApi } from '../api/endpoints'
import { ApiError } from '../api/client'
import { useAuth } from '../auth/AuthContext'
import { AiPanel } from '../ai/AiPanel'
import { Modal } from '../components/Modal'
import { StatusBadge } from '../components/StatusBadge'
import { formatDate, formatDateTime, formatBytes } from '../components/format'
import type { DocumentItem, Project } from '../types'

const PROJECT_STATUSES = ['Planning', 'Active', 'OnHold', 'Completed', 'Cancelled']

export function ProjectDetailPage() {
  const { id = '' } = useParams()
  const { isConsultant } = useAuth()
  const [project, setProject] = useState<Project | null>(null)
  const [documents, setDocuments] = useState<DocumentItem[]>([])
  const [error, setError] = useState<string | null>(null)
  const [editing, setEditing] = useState(false)

  const loadProject = () => projectsApi.get(id).then(setProject)
  const loadDocuments = () => documentsApi.list(id).then(setDocuments)

  useEffect(() => {
    Promise.all([loadProject(), loadDocuments()]).catch(() => setError('Could not load this project.'))
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [id])

  if (error) return <div className="empty">{error}</div>
  if (!project) return <div className="empty">Loading project…</div>

  return (
    <div className="stack">
      <div>
        <Link to="/projects" className="muted">
          ← Projects
        </Link>
      </div>

      <div className="page-header">
        <div>
          <div className="row" style={{ gap: '0.75rem' }}>
            <h1>{project.name}</h1>
            <StatusBadge value={project.status} />
          </div>
          <p className="muted">
            {project.clientName} · Started {formatDate(project.startDate)}
            {project.targetEndDate ? ` · Target ${formatDate(project.targetEndDate)}` : ''}
          </p>
        </div>
        {isConsultant && (
          <button className="btn btn-secondary" onClick={() => setEditing(true)}>
            Edit
          </button>
        )}
      </div>

      {project.description && (
        <div className="card">
          <p style={{ margin: 0, whiteSpace: 'pre-wrap' }}>{project.description}</p>
        </div>
      )}

      <AiPanel action="Generate status digest" run={(onChunk, signal) => aiApi.projectDigest(id, onChunk, signal)} />

      <DocumentsPanel
        projectId={id}
        documents={documents}
        onChanged={() => {
          loadDocuments()
          loadProject()
        }}
      />

      {editing && project && (
        <EditProjectModal
          project={project}
          onClose={() => setEditing(false)}
          onSaved={(updated) => {
            setProject(updated)
            setEditing(false)
          }}
        />
      )}
    </div>
  )
}

function DocumentsPanel({
  projectId,
  documents,
  onChanged,
}: {
  projectId: string
  documents: DocumentItem[]
  onChanged: () => void
}) {
  const fileRef = useRef<HTMLInputElement>(null)
  const [uploading, setUploading] = useState(false)
  const [error, setError] = useState<string | null>(null)

  const handleUpload = async (file: File) => {
    setError(null)
    setUploading(true)
    try {
      await documentsApi.upload(projectId, file)
      onChanged()
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Upload failed.')
    } finally {
      setUploading(false)
      if (fileRef.current) fileRef.current.value = ''
    }
  }

  return (
    <div className="card">
      <div className="row between" style={{ marginBottom: '0.75rem' }}>
        <h3>Documents</h3>
        <div>
          <input
            ref={fileRef}
            type="file"
            style={{ display: 'none' }}
            onChange={(e) => {
              const file = e.target.files?.[0]
              if (file) handleUpload(file)
            }}
          />
          <button className="btn btn-sm" disabled={uploading} onClick={() => fileRef.current?.click()}>
            {uploading ? 'Uploading…' : 'Upload'}
          </button>
        </div>
      </div>

      {error && <p className="error-text">{error}</p>}

      {documents.length === 0 ? (
        <p className="muted">No documents shared yet.</p>
      ) : (
        <table className="table">
          <thead>
            <tr>
              <th>File</th>
              <th className="num">Size</th>
              <th>Uploaded by</th>
              <th>Date</th>
              <th></th>
            </tr>
          </thead>
          <tbody>
            {documents.map((d) => (
              <tr key={d.id}>
                <td><strong>{d.fileName}</strong></td>
                <td className="num muted">{formatBytes(d.sizeBytes)}</td>
                <td className="muted">{d.uploadedByName}</td>
                <td className="muted">{formatDateTime(d.createdAt)}</td>
                <td>
                  <button className="btn btn-secondary btn-sm" onClick={() => documentsApi.download(d.id, d.fileName)}>
                    Download
                  </button>
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </div>
  )
}

function EditProjectModal({
  project,
  onClose,
  onSaved,
}: {
  project: Project
  onClose: () => void
  onSaved: (project: Project) => void
}) {
  const [name, setName] = useState(project.name)
  const [description, setDescription] = useState(project.description)
  const [status, setStatus] = useState(project.status)
  const [targetEndDate, setTargetEndDate] = useState(project.targetEndDate ?? '')
  const [error, setError] = useState<string | null>(null)
  const [submitting, setSubmitting] = useState(false)

  const submit = async (e: FormEvent) => {
    e.preventDefault()
    setError(null)
    setSubmitting(true)
    try {
      const updated = await projectsApi.update(project.id, {
        name,
        description,
        status,
        targetEndDate: targetEndDate || null,
      })
      onSaved(updated)
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not save changes.')
      setSubmitting(false)
    }
  }

  return (
    <Modal title="Edit project" onClose={onClose}>
      <form onSubmit={submit}>
        <div className="field">
          <label htmlFor="edit-name">Name</label>
          <input id="edit-name" value={name} onChange={(e) => setName(e.target.value)} required />
        </div>
        <div className="field">
          <label htmlFor="edit-status">Status</label>
          <select id="edit-status" value={status} onChange={(e) => setStatus(e.target.value)}>
            {PROJECT_STATUSES.map((s) => (
              <option key={s} value={s}>
                {s}
              </option>
            ))}
          </select>
        </div>
        <div className="field">
          <label htmlFor="edit-target">Target end date</label>
          <input id="edit-target" type="date" value={targetEndDate} onChange={(e) => setTargetEndDate(e.target.value)} />
        </div>
        <div className="field">
          <label htmlFor="edit-desc">Description</label>
          <textarea id="edit-desc" value={description} onChange={(e) => setDescription(e.target.value)} />
        </div>
        {error && <p className="error-text">{error}</p>}
        <div className="row between" style={{ marginTop: '0.5rem' }}>
          <button type="button" className="btn btn-secondary" onClick={onClose}>
            Cancel
          </button>
          <button type="submit" className="btn btn-primary" disabled={submitting}>
            {submitting ? 'Saving…' : 'Save changes'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
