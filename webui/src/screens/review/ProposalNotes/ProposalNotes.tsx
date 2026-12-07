export type ProposalNotesProps = { notes: string[] };

// What the generation noted about the proposal.
export const ProposalNotes = ({ notes }: ProposalNotesProps) => (
  <ul id="proposal-notes" className="card notes">
    {notes.map((note, index) => <li key={index} className="note">{note}</li>)}
  </ul>
);
