Feature: Factory

  @fix:2c40d06b
  Scenario Outline: FA02 build through prebuild and construction drones
    Given a new game with host, client A and client B
    And the Tesla tower is unlocked
    And <actor> has 1 Tesla tower
    When <actor> builds a Tesla tower 8 m east
    Then all peers agree
    And <actor> used 1 Tesla tower
    And no other inventory changed
    And all prebuilds are built
    And all peers agree
    And no peer logged an error

    Examples:
      | actor    |
      | host     |
      | client A |

  @fix:6b52240a
  Scenario Outline: FA06 dismantle refunds only the actor
    Given a new game with host, client A and client B
    And the Tesla tower is unlocked
    And <builder> has 1 Tesla tower
    And <builder> has built a Tesla tower 8 m east
    When <actor> dismantles the Tesla tower
    Then <actor> got 1 Tesla tower back
    And no other inventory changed
    And all peers agree
    And no peer logged an error

    Examples:
      | builder  | actor    |
      | host     | host     |
      | client A | client A |
      | host     | client A |

  @fix:81777323
  Scenario Outline: FA08 upgrade without items is refused
    Given a new game with host, client A and client B
    And the Assembling machine Mk.I is unlocked
    And <builder> has 1 Assembling machine Mk.I
    And <builder> has built an Assembling machine Mk.I 10 m east
    When <actor> upgrades the Assembling machine Mk.I
    Then no inventory changed
    And there is 1 Assembling machine Mk.I
    And all peers agree
    And no peer logged an error

    Examples:
      | builder  | actor    |
      | host     | host     |
      | client A | client A |
      | host     | client A |

  # Shows the upgrade itself works, so the refusal above comes from the item check.
  Scenario: FA08 upgrade with items
    Given a new game with host, client A and client B
    And the Assembling machine Mk.I is unlocked
    And host has 1 Assembling machine Mk.I
    And host has built an Assembling machine Mk.I 10 m east
    And client A has 1 Assembling machine Mk.II
    When client A upgrades the Assembling machine Mk.I
    Then client A used 1 Assembling machine Mk.II and got 1 Assembling machine Mk.I back
    And no other inventory changed
    And there is 1 Assembling machine Mk.II
    And all peers agree
    And no peer logged an error
