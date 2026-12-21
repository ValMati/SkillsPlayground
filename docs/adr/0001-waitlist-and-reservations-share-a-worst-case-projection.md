# Waitlist and Reservations share a worst-case projection

Users can ask for an Item either as soon as possible (Waitlist) or for specific dates (Reservation), and the two must never collide. We decided that both are resolved against one projection per Item: each active Loan, each User in the Waitlist (in FIFO order) and each accepted Reservation is laid out on a timeline across the Item's Copies, assuming the worst case — every Waitlist User collects at the end of their Pickup Window and keeps the Copy for the full Loan Period, and an Overdue Loan is returned one Loan Period after today. A Reservation is accepted only if, at the moment it is requested, at least one Copy is free for its whole range in that projection; once accepted it never moves. Each Waitlist User is placed before the first Reservation their worst-case Loan would not overlap, and after it otherwise.

## Consequences

- The projection is recomputed on every event (early Return, Overdue Loan, expired Hold, cancellation, Copy added or retired, Loan Period changed). Waitlist positions are never stored as decisions, so an early Return can move a Waitlist User ahead of a Reservation, and a delay can push them behind it.
- Accepted Reservations are commitments; the projection is only an estimate. When Overdue Loans or retired Copies leave a Reservation without a Copy in the worst case, it becomes At Risk: its User sees a warning and the Manager sees it next to the Overdue Loans. Nothing is cancelled automatically.
- The projected return of an Overdue Loan is a planning assumption, not a promise, and it moves forward each day until the Return is confirmed. An Overdue Loan therefore delays its Item without blocking it indefinitely, but a Reservation accepted behind it can still become At Risk if the Copy does not come back.
- There are no Loans with a shortened due date. A gap too short for a full Loan Period stays unused unless someone makes a Reservation that fits it.
- Users see the earliest date they could get the Copy, while acceptance uses the worst case. These two dates differ on purpose.
- A Loan Period change applies only to Loans that start afterwards; active Loans and accepted Reservations keep their dates.

## Considered Options

- **Waitlist only**: simple, but users who need equipment on specific dates (a release, a trip) get no guarantee.
- **Reservation calendar only**: guarantees dates, but forces everyone to pick dates even when they just want "next available".
- **Shorten Loans to fit before a Reservation**: uses every gap, but makes due dates unpredictable and adds a second way to compute them; rejected in favour of a fixed Loan Period per Category.
- **Expected-case projection**: frees more slots, but lets ordinary, on-time Users invade accepted Reservations.

## Example

Pixel 8 has one Copy, a 14-day Loan Period and a 2-working-day Pickup Window. Ana's Loan is due on 10 January and Luis is on the Waitlist, projected to keep the Copy until 26 January at the latest. Marta's Reservation for 20–27 January is refused; her Reservation for 1–7 February is accepted. Pedro then joins the Waitlist: in the worst case he collects on 28 January and returns the Copy on 11 February, which would overlap Marta's Reservation, so he is placed after her Reservation.
