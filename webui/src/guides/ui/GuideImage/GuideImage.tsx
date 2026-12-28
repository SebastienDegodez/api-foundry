// An image a team placed in its guide: its alternative text alone, nothing asked of the site that holds it.
export const GuideImage = ({ alt }: { alt?: string | undefined }) => (alt ? <span className="image">{alt}</span> : null);
