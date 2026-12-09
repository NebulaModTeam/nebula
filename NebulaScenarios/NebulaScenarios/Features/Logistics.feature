Feature: Logistics

  # Client A changes one setting per row in the station's window; the host and every other peer must follow.
  @fix:b5c2e37a @fix:c60039c4
  Scenario Outline: LO03 station settings
    Given a new game with host, client A and client B
    And the Interstellar logistics station is unlocked
    And host has 1 Interstellar logistics station
    And host has built an Interstellar logistics station 20 m east
    And host has set the station's slot 1 item to Iron ore
    When client A sets the station's <setting> to <value>
    Then the station's <setting> is <value>
    And all peers agree
    And no inventory changed
    And no peer logged an error

    Examples:
      | setting             | value      |
      | slot 2 item         | Copper ore |
      | slot 1 local logic  | Demand     |
      | slot 1 remote logic | Demand     |
      | slot 1 max          | 5000       |
      | groups              | 1, 3       |
      | route priority      | Only       |
      | warp distance       | 5 AU       |
      | name                | North mine |
      | charge power        | 150 MW     |

  # Routes hold for the whole galaxy, so every peer must know a route a client adds.
  @fix:8589b11f
  Scenario: LO13 planet route
    Given a new game with host, client A and client B
    When client A adds a route from its planet to another planet for Iron ore
    Then every peer has 1 planet route for Iron ore
    And all peers agree
    And no inventory changed
    And no peer logged an error
