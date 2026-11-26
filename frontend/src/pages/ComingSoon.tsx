export function ComingSoon({ title }: { title: string }) {
  return (
    <div className="stack">
      <div className="page-header">
        <h1>{title}</h1>
      </div>
      <div className="card empty">This section is being built in an upcoming change.</div>
    </div>
  )
}
